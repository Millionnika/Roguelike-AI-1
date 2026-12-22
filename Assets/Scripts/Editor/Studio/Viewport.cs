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
    Vector2 pan;
    float zoom = 65, step = .1f, thrust = 1;
    bool frame, snap, mirror, boost;
    int layers = -1, vertex = -1, dragId;
    bool resize;
    Vector2 grabOffset;
    Rect view;
    static readonly string[] Layers = {"Сетка","Спрайты","Точки","Дуги","Щит","Дрон","Коллайдер","Зона","Тяга"};
    bool Layer(int i) => (layers & (1<<i)) != 0;
    Vector2 Pixel(Vector3 p) => view.size*.5f+pan+new Vector2(p.x,-p.y)*zoom;
    Vector2 World(Vector2 pt)
    {
        var v = (pt-view.size*.5f-pan)/zoom;
        v.y = -v.y;
        return snap ? new Vector2(Mathf.Round(v.x/step),Mathf.Round(v.y/step))*step : v;
    }
    void CanvasView()
    {
        if (!data) { GUILayout.Label("Выберите объект в каталоге", EditorStyles.centeredGreyMiniLabel); return; }
        GUILayout.Label(current.path,EditorStyles.miniLabel);
        if (nodes.Count==0)
        {
            if (data is ModuleDataSO m && m.icon) GUILayout.Box(m.icon.texture,GUILayout.MaxHeight(180));
            Usage();
            return;
        }
        if (mode == Mode.UI) ScreenBar();
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            layers = EditorGUILayout.MaskField(layers, Layers,GUILayout.Width(90));
            snap = GUILayout.Toggle(snap,"Snap",EditorStyles.toolbarButton);
            step = Mathf.Max(.001f,EditorGUILayout.FloatField(step,GUILayout.Width(44)));
            mirror = GUILayout.Toggle(mirror,"±X",EditorStyles.toolbarButton);
            if (GUILayout.Button("F",EditorStyles.toolbarButton)) frame=true;
            if (mode == Mode.UI) PanelPicker();
        }
        if (data is ShipDataSO || mode == Mode.Ships)
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label("Thrust",GUILayout.Width(46));
            thrust = EditorGUILayout.Slider(thrust,0,1.55f);
            boost = GUILayout.Toggle(boost,"Boost");
        }
        view = GUILayoutUtility.GetRect(100,100,GUILayout.ExpandHeight(true),GUILayout.ExpandWidth(true));
        if (view.width < 5 || view.height < 5) return;
        EditorGUI.DrawRect(view,new Color(.055f,.077f,.105f));
        GUI.BeginGroup(view);
        try
        {
            var ev = Event.current;
            if (previewButton && ev.type==EventType.KeyDown && previewKey!=KeyCode.None && ev.keyCode==previewKey && !EditorGUIUtility.editingTextField)
            { ev.Use(); TestButton(previewButton); }
            if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.F && !EditorGUIUtility.editingTextField)
            { frame=true; ev.Use(); }
            if (frame && ev.type==EventType.Repaint)
            {
                var focus = selected ? selected : nodes[0];
                var bounds = new Bounds(focus.position,Vector3.zero);
                foreach (var sr in focus.GetComponentsInChildren<SpriteRenderer>(true)) bounds.Encapsulate(sr.bounds);
                if (focus is RectTransform rect) foreach (var c in Corners(rect)) bounds.Encapsulate(c);
                zoom = Mathf.Clamp(.8f*Mathf.Min(view.width/Mathf.Max(.1f,bounds.size.x),view.height/Mathf.Max(.1f,bounds.size.y)),.002f,1200);
                pan = new Vector2(-bounds.center.x,bounds.center.y)*zoom;
                frame=false;
            }
            InputCanvas(ev);
            if (ev.type != EventType.Repaint) return;
            if (Layer(0))
            {
                float spacing = step*zoom;
                while (spacing<12) spacing*=10;
                Handles.color = new Color(.36f,.56f,.72f,.22f);
                var zero = Pixel(Vector3.zero);
                for(float x=zero.x%spacing;x<view.width;x+=spacing) Handles.DrawLine(new Vector2(x,0),new Vector2(x,view.height));
                for(float y=zero.y%spacing;y<view.height;y+=spacing) Handles.DrawLine(new Vector2(0,y),new Vector2(view.width,y));
            }
            foreach (var t in nodes.Where(Visible).OrderBy(t=>t.TryGetComponent<SpriteRenderer>(out var s)?s.sortingOrder:0))
                DrawNode(t);
            foreach (var t in nodes)
            {
                if (!Visible(t)) continue;
                if (t is not RectTransform && Layer(2)) Dot(Pixel(t.position),t==selected?Color.yellow:Color.cyan);
                if (Layer(6) && t.TryGetComponent<PolygonCollider2D>(out var poly))
                {
                    var points = poly.points;
                    Handles.color = Color.green;
                    for(int i=0;i<points.Length;i++)
                    {
                        var p = Pixel(t.TransformPoint(points[i]+poly.offset));
                        Handles.DrawLine(p,Pixel(t.TransformPoint(points[(i+1)%points.Length]+poly.offset)));
                        if (selected==t) Dot(p,Color.green);
                    }
                }
            }
            if (selected)
            {
                if (selected is RectTransform r)
                {
                    var box=Box(r);
                    Handles.DrawSolidRectangleWithOutline(box,Color.clear,Color.yellow);
                    Dot(box.max,Color.yellow);
                }
                else GUI.Label(new Rect(Pixel(selected.position)+Vector2.one*6,new Vector2(200,20)),selected.name);
            }
        }
        finally { GUI.EndGroup(); Handles.color=Color.white; }
    }

    bool Visible(Transform t) => t && (hud ? t.name!="UnifiedGameMenu" &&
        (!menuRoot || !t.IsChildOf(menuRoot)) && t.gameObject.activeInHierarchy : !panel || t.IsChildOf(panel));
    static Vector3[] Corners(RectTransform r)
    {
        var c = new Vector3[4];
        r.GetWorldCorners(c);
        return c;
    }
    Rect Box(RectTransform r)
    {
        var c = Corners(r);
        var a=Pixel(c[1]); var b=Pixel(c[3]);
        return Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
    }
    static void Dot(Vector2 p,Color color) => EditorGUI.DrawRect(new Rect(p-Vector2.one*3,Vector2.one*6),color);
    void DrawNode(Transform t)
    {
        var p=Pixel(t.position);
        if (t is RectTransform r)
        {
            var box=Box(r);
            if (Layer(1) && t.TryGetComponent<Image>(out var img))
            {
                if (img.sprite) Blit(box,img.sprite,img.color);
                else EditorGUI.DrawRect(box,img.color);
            }
            if (t.TryGetComponent<TMPro.TMP_Text>(out var text))
                GUI.Label(box,text.text,new GUIStyle(EditorStyles.label){normal={textColor=text.color},fontSize=Mathf.Clamp((int)(text.fontSize*zoom*Mathf.Abs(t.lossyScale.y)),7,90)});
            if (Layer(2)) Handles.DrawSolidRectangleWithOutline(box,Color.clear,new Color(0,1,1,.25f));
            if (t.TryGetComponent<UIRectBorder>(out var border))
                Handles.DrawSolidRectangleWithOutline(box,Color.clear,border.color);
            return;
        }
        if (Layer(1) && t.TryGetComponent<SpriteRenderer>(out var s) && s.sprite)
        {
            var size = Vector2.Scale(s.sprite.bounds.size,t.lossyScale)*zoom;
            var center=Pixel(t.TransformPoint(s.sprite.bounds.center));
            if (Layer(8) && t.name.Contains("Booster")) size.y *= boost ? 1.55f : thrust;
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(-t.eulerAngles.z,center);
            Blit(new Rect(center-size*.5f,size),s.sprite,s.color);
            GUI.matrix=matrix;
        }
        if (Layer(3) && t.name.StartsWith("WeaponMount") && data is ShipDataSO ship &&
            int.TryParse(t.name.Split('_').Last(),out int n) && n>0 && n<=ship.startingWeapons.Count && ship.startingWeapons[n-1])
        {
            float angle=ship.startingWeapons[n-1].firingAngle;
            Handles.color=new Color(.2f,.9f,1,.16f);
            Handles.DrawSolidArc(p,Vector3.forward,Quaternion.Euler(0,0,-t.eulerAngles.z-angle/2)*Vector3.down,angle,zoom*2);
        }
        if (Layer(7) && t.TryGetComponent<AlliedRepairBase>(out var b))
        { Handles.color=Color.green; Handles.DrawWireDisc(p,Vector3.forward,b.DefenseZoneRadius*zoom); }
        if (root && t == root.transform)
        {
            float radius = root.GetComponentsInChildren<SpriteRenderer>(true).Select(sr=>sr.bounds.extents.magnitude).DefaultIfEmpty(1).Max()*zoom;
            if (Layer(4)) { Handles.color=Color.cyan; Handles.DrawWireDisc(p,Vector3.forward,radius); }
            if (Layer(5) && data is ShipDataSO d && d.companionDroneEnabled)
            { Handles.color=Color.yellow; Handles.DrawWireDisc(p,Vector3.forward,radius*1.35f); }
        }
    }
    static void Blit(Rect rect,Sprite sprite,Color color)
    {
        var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
        var old=GUI.color;
        GUI.color=color;
        GUI.DrawTextureWithTexCoords(rect,sprite.texture,Rect.MinMaxRect(uv.x,uv.y,uv.z,uv.w));
        GUI.color=old;
    }

    void InputCanvas(Event e)
    {
        var mouse=e.mousePosition;
        int id=GUIUtility.GetControlID(FocusType.Passive);
        if (GUIUtility.hotControl==id && e.type==EventType.MouseUp)
        { GUIUtility.hotControl=0; Undo.CollapseUndoOperations(dragId); e.Use(); return; }
        if (!new Rect(Vector2.zero,view.size).Contains(mouse)) return;
        if (e.type==EventType.ScrollWheel)
        {
            var old=zoom;
            zoom=Mathf.Clamp(zoom*Mathf.Pow(1.09f,-e.delta.y),.002f,2000);
            pan+=(mouse-view.size*.5f-pan)*(1-zoom/old);
            e.Use(); Repaint();
        }
        if (e.type==EventType.MouseDown && e.button<=1)
        {
            vertex=-1;
            resize=false;
            if (e.button==0 && !e.alt)
            {
                if (selected is RectTransform r) resize=Vector2.Distance(Box(r).max,mouse)<8;
                if (Layer(6) && selected && selected.TryGetComponent<PolygonCollider2D>(out var c))
                    vertex=Array.FindIndex(c.points,v=>Vector2.Distance(Pixel(selected.TransformPoint(v+c.offset)),mouse)<7);
                if (!resize && vertex<0)
                {
                    selected=nodes.LastOrDefault(t=>Visible(t) && (t is RectTransform rt ? Box(rt).Contains(mouse)
                        : Layer(2) && Vector2.Distance(Pixel(t.position),mouse)<8));
                    if (selected is RectTransform && !e.shift && selected.GetComponentInParent<Button>(true) is Button button)
                        selected=button.transform;
                    if (!selected) return;
                    inspector=Vector2.zero;
                }
            }
            grabOffset=selected ? Pixel(selected.position)-mouse : Vector2.zero;
            dragId=Undo.GetCurrentGroup();
            GUIUtility.hotControl=id;
            e.Use();
        }
        if (e.type!=EventType.MouseDrag || GUIUtility.hotControl!=id) return;
        if (e.button==1 || e.alt) pan+=e.delta;
        else if (selected)
        {
            var world=World(mouse);
            if (vertex>=0)
            {
                var c=selected.GetComponent<PolygonCollider2D>();
                var points=c.points;
                Undo.RecordObject(c,"Контур");
                points[vertex]=(Vector2)selected.InverseTransformPoint(world)-c.offset;
                c.points=points;
                Touch(c);
            }
            else if (resize && selected is RectTransform rect)
            {
                Undo.RecordObject(rect,"Размер");
                Vector2 delta=(Vector2)rect.InverseTransformPoint(world)-new Vector2(rect.rect.xMax,rect.rect.yMin);
                rect.sizeDelta+=new Vector2(delta.x,-delta.y);
                rect.anchoredPosition+=Vector2.Scale(delta,new Vector2(rect.pivot.x,1-rect.pivot.y));
                Touch(rect);
            }
            else if (!root || selected!=root.transform)
            {
                Undo.RecordObject(selected,"Перемещение");
                var v=selected.position+(Vector3)(e.delta/zoom*new Vector2(1,-1));
                if (snap) { world=World(mouse+grabOffset); v.x=world.x; v.y=world.y; }
                selected.position=v;
                Touch(selected);
                if (mirror && partner && partner!=selected && partner.parent==selected.parent)
                {
                    Undo.RecordObject(partner,"Симметрия");
                    partner.localPosition=Vector3.Scale(selected.localPosition,new Vector3(-1,1,1));
                    Touch(partner);
                }
            }
        }
        e.Use(); Repaint();
    }
}
