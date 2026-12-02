using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class BuildingColliderGenerator : EditorWindow
{
    enum Kind { Mesh, Box }
    class Entry { public MeshFilter mf; public string group, category; public bool selected, automatic; public Kind kind; }
    GameObject root, scannedRoot;
    readonly List<Entry> entries = new List<Entry>();
    readonly Dictionary<string,bool> folds = new Dictionary<string,bool>();
    Vector2 scroll;
    const string Label = "BuildingColliderGeneratorV3";
    [MenuItem("Tools/建筑碰撞生成器 V3")]
    static void Open() => GetWindow<BuildingColliderGenerator>("建筑碰撞 V3");
    bool ValidRoot => root && root.scene.IsValid() && !EditorUtility.IsPersistent(root) && !EditorApplication.isPlayingOrWillChangePlaymode;
    void OnGUI() {
        EditorGUILayout.HelpBox("仅处理场景内选定建筑。自动识别按名称进行，不能保证通道畅通。未知模型默认不选。", MessageType.Info);
        EditorGUI.BeginChangeCheck();
        root = (GameObject)EditorGUILayout.ObjectField("建筑父物体",root,typeof(GameObject),true);
        if(GUILayout.Button("使用当前选中物体")) root=Selection.activeGameObject;
        if(EditorGUI.EndChangeCheck() || root != scannedRoot) entries.Clear();
        using(new EditorGUI.DisabledScope(!ValidRoot)) {
            if(GUILayout.Button("扫描建筑")) Scan();
        }
        if(entries.Count==0) return;
        EditorGUILayout.LabelField($"候选 {entries.Count} | 自动 {entries.Count(e=>e.automatic)} | 已选 {entries.Count(e=>e.selected)}");
        if(GUILayout.Button("恢复自动识别")) foreach(var e in entries) e.selected=e.automatic;
        scroll=EditorGUILayout.BeginScrollView(scroll);
        foreach(var g in entries.GroupBy(e=>e.group)) {
            if(!Header(g.Key,g.Key,g.ToList())) continue;
            EditorGUI.indentLevel++;
            foreach(var c in g.GroupBy(e=>e.category)) {
                if(!Header(g.Key+"/"+c.Key,c.Key,c.ToList())) continue;
                EditorGUI.indentLevel++;
                foreach(var e in c) {
                    if(!e.mf) continue;
                    EditorGUILayout.BeginHorizontal();
                    e.selected=EditorGUILayout.Toggle(e.selected,GUILayout.Width(35));
                    if(GUILayout.Button(e.mf.name,EditorStyles.linkLabel)) { Selection.activeGameObject=e.mf.gameObject; EditorGUIUtility.PingObject(e.mf); }
                    e.kind=(Kind)EditorGUILayout.EnumPopup(e.kind,GUILayout.Width(65));
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUI.indentLevel--;
            }
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndScrollView();
        using(new EditorGUI.DisabledScope(!ValidRoot || scannedRoot!=root)) {
            if(GUILayout.Button("生成已选碰撞体")) Generate();
            if(GUILayout.Button("清理 V3 生成的碰撞体")) Clean();
        }
    }
    bool Header(string key,string title,List<Entry> list) {
        int n=list.Count(e=>e.selected); bool open=folds.TryGetValue(key,out var v)&&v;
        EditorGUILayout.BeginHorizontal();
        open=EditorGUILayout.Foldout(open,$"{title} ({n}/{list.Count})",true); folds[key]=open;
        EditorGUI.showMixedValue=n>0&&n<list.Count;
        EditorGUI.BeginChangeCheck(); bool all=EditorGUILayout.Toggle(n==list.Count,GUILayout.Width(35));
        if(EditorGUI.EndChangeCheck()) foreach(var e in list) e.selected=all;
        EditorGUI.showMixedValue=false;
        if(GUILayout.Button("全选",GUILayout.Width(42))) foreach(var e in list) e.selected=true;
        if(GUILayout.Button("取消",GUILayout.Width(42))) foreach(var e in list) e.selected=false;
        EditorGUILayout.EndHorizontal(); return open;
    }
    static bool Has(string n,params string[] words)=>words.Any(w=>n.Contains(w));
    void Scan() {
        entries.Clear(); scannedRoot=root;
        foreach(var mf in root.GetComponentsInChildren<MeshFilter>(true)) {
            if(!mf.sharedMesh || !mf.gameObject.activeInHierarchy || mf.GetComponentInParent<Rigidbody>() || mf.GetComponent<Collider>() || HasGenerated(mf.transform)) continue;
            var renderer=mf.GetComponent<MeshRenderer>(); if(!renderer || !renderer.enabled) continue;
            var e=new Entry{mf=mf,kind=Kind.Mesh}; Classify(e,mf.name.ToLowerInvariant()); e.selected=e.automatic; entries.Add(e);
        }
        entries.Sort((a,b)=>string.CompareOrdinal(a.mf.name,b.mf.name));
    }
    static void Set(Entry e,string g,string c,bool auto,Kind kind=Kind.Mesh){e.group=g;e.category=c;e.automatic=auto;e.kind=kind;}
    static void Classify(Entry e,string n) {
        if(Has(n,"backup","ref |","cutter","backdrop")) Set(e,"待确认","备份及辅助模型",false);
        else if(Has(n,"spotlight","downlight","ceiling light","lighting track","exhaust fan","cctv","speaker","灯","摄像头","排风扇","aluminium track")) Set(e,"无需碰撞","设备",false);
        else if(Has(n,"rubble","rebar","fissure","burn scar","broken concrete lip","poster","条纹装饰","fracture","planting","moulding","trim","panel seam","joint")) Set(e,"无需碰撞","装饰及碎片",false);
        else if(Has(n,"door","sliding glass leaf","门")) Set(e,"门窗结构","可开关门及门框",false);
        else if(Has(n,"shattered","cracked","scaffold","broken pine","collapse","blasted opening")) Set(e,"破损结构","破损构件",false);
        else if(Has(n,"mullion","transom","jamb","stile","sill")) Set(e,"门窗结构","框架",false);
        else if(Has(n,"balustrade","guardrail","handrail","parapet","栏杆","rail post","railing")) Set(e,"通行结构","栏杆",true);
        else if(Has(n,"landing","threshold","平台")) Set(e,"通行结构","平台及入口",true);
        else if(Has(n,"stair tread","stair flight","stone stair","楼梯","踏步")) Set(e,"通行结构","楼梯踏步",true);
        else if(Has(n,"glass","glazing","curtain wall","窗","玻璃")) Set(e,"门窗结构","固定玻璃及窗",true);
        else if(Has(n,"wall","墙","inner pier")) Set(e,"建筑主体","墙体",true);
        else if(Has(n,"floor","地板","楼板")) Set(e,"建筑主体","地板",true);
        else if(Has(n,"roof deck","roof terrace","roof promenade","terrace","屋顶")) Set(e,"建筑主体","屋顶及露台",true);
        else if(Has(n,"ceiling panel","layered ceiling","天花板")) Set(e,"建筑主体","天花板",true);
        else if(Has(n,"pilotis","柱子","column","steel post")) Set(e,"建筑主体","柱子",true);
        else if(Has(n,"前台","fire cabinet")) Set(e,"室内物件","前台及消防柜",true,Kind.Box);
        else if(Has(n,"立方体","cube")) Set(e,"待确认","立方体",false);
        else Set(e,"待确认","其他未识别模型",false);
    }
    // Dedicated generated child, identified by a persistent component reference stored in an editor-only scene object via name + hide flags is avoided.
    // A separate marker component records ownership explicitly.
    static bool HasGenerated(Transform t)=>t.GetComponentsInChildren<BuildingColliderV3Marker>(true).Any(m=>m.transform.parent==t && m.owner==t.gameObject);
    void Generate(){
        var chosen=entries.Where(e=>e.selected&&e.mf).ToList();
        if(!EditorUtility.DisplayDialog("确认生成",$"将处理 {chosen.Count} 个模型。请检查门洞和楼梯口。","生成","取消"))return;
        Undo.IncrementCurrentGroup(); int group=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("建筑碰撞 V3"); int made=0,failed=0;
        try { foreach(var e in chosen){
            var mf=e.mf; if(!mf || !mf.sharedMesh || !mf.transform.IsChildOf(root.transform) || mf.GetComponentInParent<Rigidbody>() || mf.GetComponent<Collider>() || HasGenerated(mf.transform))continue;
            GameObject go=null;
            try { go=new GameObject("__BCG_V3_Collision"); Undo.RegisterCreatedObjectUndo(go,"生成碰撞"); Undo.SetTransformParent(go.transform,mf.transform,"设置父物体"); go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;go.transform.localScale=Vector3.one;go.layer=mf.gameObject.layer;
                var marker=Undo.AddComponent<BuildingColliderV3Marker>(go);marker.owner=mf.gameObject;
                if(e.kind==Kind.Box){var box=Undo.AddComponent<BoxCollider>(go);box.center=mf.sharedMesh.bounds.center;box.size=Vector3.Max(mf.sharedMesh.bounds.size,Vector3.one*0.01f);}
                else {var mc=Undo.AddComponent<MeshCollider>(go);mc.convex=false;mc.sharedMesh=mf.sharedMesh;}
                made++;
            } catch(Exception ex){failed++; if(go)Undo.DestroyObjectImmediate(go);Debug.LogWarning(ex.Message,mf);}
        }} finally {Undo.CollapseUndoOperations(group);EditorSceneManager.MarkSceneDirty(root.scene);}
        EditorUtility.DisplayDialog("完成",$"生成 {made}，异常 {failed}。请进入游戏测试。","确定"); Scan();
    }
    void Clean(){
        if(!EditorUtility.DisplayDialog("清理","仅删除 V3 标记的独立碰撞子物体。","清理","取消"))return;
        Undo.IncrementCurrentGroup();int g=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("清理建筑碰撞 V3");
        foreach(var m in root.GetComponentsInChildren<BuildingColliderV3Marker>(true)) if(m && m.owner && m.transform.parent==m.owner.transform && m.gameObject.name=="__BCG_V3_Collision" && m.transform.childCount==0 && m.GetComponents<Component>().All(c=>c is Transform || c is Collider || c is BuildingColliderV3Marker)) Undo.DestroyObjectImmediate(m.gameObject);
        Undo.CollapseUndoOperations(g);EditorSceneManager.MarkSceneDirty(root.scene);Scan();
    }
}
