using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Building Collider Generator V2
/// Put this file in Assets/Editor/BuildingColliderGenerator.cs.
/// Scans a selected building root and separates recognized structure, manual-review objects,
/// and objects intentionally excluded by name rules.
/// </summary>
public class BuildingColliderGenerator : EditorWindow
{
    private enum ColliderKind { Box, Mesh }
    private enum ObjectGroup { Structural, ManualReview, Excluded }

    [Serializable]
    private class Entry
    {
        public GameObject go;
        public Mesh mesh;
        public bool include;
        public ColliderKind kind;
        public ObjectGroup group;
        public string category;
        public string note;
        public float maxDimension;
    }

    [SerializeField] private GameObject root;
    [SerializeField] private float minStructuralDimension = 0.15f;
    [SerializeField] private bool showManualReview = true;
    [SerializeField] private bool skipExistingColliders = true;
    [SerializeField] private List<Entry> entries = new List<Entry>();

    private Vector2 listScroll;
    private bool foldStructural = true;
    private bool foldManual = true;
    private bool foldExcluded;
    private int scanned;
    private int noMesh;
    private int alreadyHasCollider;
    private int selectedCount;
    private int structuralCount;
    private int manualCount;
    private int excludedCount;

    private const string GeneratedName = "BCG_Generated";

    [MenuItem("Tools/Building Collider Generator V2")]
    private static void Open()
    {
        GetWindow<BuildingColliderGenerator>("Building Colliders V2");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Building Collider Generator V2", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "针对当前美术馆 FBX 的命名规则。只把明确识别的建筑主体列为默认候选；楼梯踏步、玻璃门窗、碎石、烧痕和装饰件不会自动生成碰撞。",
            MessageType.Info);

        root = (GameObject)EditorGUILayout.ObjectField("Building Root", root, typeof(GameObject), true);
        minStructuralDimension = EditorGUILayout.FloatField("最小主体尺寸（世界单位）", minStructuralDimension);
        skipExistingColliders = EditorGUILayout.Toggle("跳过已有 Collider 的物体", skipExistingColliders);
        showManualReview = EditorGUILayout.Toggle("显示待人工确认物体", showManualReview);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("使用当前选中物体"))
        {
            if (Selection.activeGameObject != null) root = Selection.activeGameObject;
        }
        GUI.enabled = root != null;
        if (GUILayout.Button("扫描建筑"))
            Scan();
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        if (entries.Count == 0)
        {
            EditorGUILayout.HelpBox("先选择建筑父物体，再点击“扫描建筑”。", MessageType.None);
            return;
        }

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField(
            "扫描 " + scanned + " | 主体候选 " + structuralCount +
            " | 待确认 " + manualCount + " | 排除 " + excludedCount +
            " | 无网格 " + noMesh + " | 已有碰撞 " + alreadyHasCollider,
            EditorStyles.miniLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("只勾选主体候选")) SetGroup(ObjectGroup.Structural, true);
        if (GUILayout.Button("全部取消")) SetAll(false);
        EditorGUILayout.EndHorizontal();

        listScroll = EditorGUILayout.BeginScrollView(listScroll);

        foldStructural = EditorGUILayout.Foldout(foldStructural, "主体候选（默认勾选） " + structuralCount, true);
        if (foldStructural) DrawGroup(ObjectGroup.Structural);

        if (showManualReview)
        {
            foldManual = EditorGUILayout.Foldout(foldManual, "待人工确认（默认不勾选） " + manualCount, true);
            if (foldManual) DrawGroup(ObjectGroup.ManualReview);
        }

        foldExcluded = EditorGUILayout.Foldout(foldExcluded, "已排除（不生成） " + excludedCount, true);
        if (foldExcluded) DrawGroup(ObjectGroup.Excluded);

        EditorGUILayout.EndScrollView();

        selectedCount = CountSelected();
        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox("当前勾选 " + selectedCount + " 个物体。生成前请确认楼板洞口、门洞和楼梯区域没有被封住。", MessageType.Warning);

        GUI.enabled = root != null && selectedCount > 0;
        if (GUILayout.Button("生成已勾选碰撞体", GUILayout.Height(32)))
            Generate();
        GUI.enabled = true;

        if (GUILayout.Button("只清理本工具生成的碰撞体"))
            RemoveGenerated();
    }

    private void DrawGroup(ObjectGroup group)
    {
        foreach (Entry e in entries)
        {
            if (e == null || e.go == null || e.group != group) continue;

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            if (group != ObjectGroup.Excluded)
                e.include = EditorGUILayout.Toggle(e.include, GUILayout.Width(18));
            else
                GUILayout.Space(22);

            if (GUILayout.Button(e.go.name, EditorStyles.linkLabel))
            {
                Selection.activeGameObject = e.go;
                EditorGUIUtility.PingObject(e.go);
            }

            if (group != ObjectGroup.Excluded)
                e.kind = (ColliderKind)EditorGUILayout.EnumPopup(e.kind, GUILayout.Width(72));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField(
                e.category + " | " + e.note + " | 最大尺寸 " + e.maxDimension.ToString("F2"),
                EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }
    }

    private void Scan()
    {
        entries.Clear();
        scanned = noMesh = alreadyHasCollider = structuralCount = manualCount = excludedCount = 0;
        if (root == null) return;

        MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter mf in filters)
        {
            if (mf == null || mf.gameObject == root) continue;
            scanned++;

            Mesh mesh = mf.sharedMesh;
            if (mesh == null)
            {
                noMesh++;
                continue;
            }

            GameObject go = mf.gameObject;
            if (skipExistingColliders && go.GetComponent<Collider>() != null)
            {
                alreadyHasCollider++;
                continue;
            }

            float maxDim = GetMaxWorldDimension(mf);
            if (maxDim < minStructuralDimension)
            {
                AddEntry(go, mesh, false, ColliderKind.Box, ObjectGroup.Excluded,
                    "尺寸过滤", "小于最小主体尺寸", maxDim);
                continue;
            }

            string n = go.name.ToLowerInvariant();
            ObjectGroup group;
            ColliderKind kind;
            string category;
            string note;

            Classify(n, out group, out kind, out category, out note);

            bool include = group == ObjectGroup.Structural;
            AddEntry(go, mesh, include, kind, group, category, note, maxDim);
        }

        Repaint();
    }

    private void Classify(string n, out ObjectGroup group, out ColliderKind kind, out string category, out string note)
    {
        kind = ColliderKind.Mesh;
        group = ObjectGroup.ManualReview;
        category = "待确认";
        note = "名称未命中明确规则";

        // Decorative, tiny-detail, and loose debris: never auto-select.
        if (HasAny(n, "rubble", "broken concrete", "fracture", "fissure", "burn scar",
            "rebar", "scar", "crack", "debris", "碎石", "钢筋", "裂纹", "烧痕"))
        {
            group = ObjectGroup.Excluded; category = "碎片/表面破损"; note = "默认排除，不作为行走表面";
            return;
        }

        // Openings and transparent elements require separate decisions to avoid sealing routes.
        if (HasAny(n, "door", "glass", "glazing", "window", "sidelight", "transom",
            "mullion", "handle", "门", "玻璃", "窗"))
        {
            group = ObjectGroup.Excluded; category = "门窗/玻璃"; note = "默认排除，避免封闭入口或误挡通行";
            return;
        }

        // Stair treads, flights and rails are handled as a dedicated stair pass/ramp.
        if (HasAny(n, "stair tread", "stair flight", "concrete stair", "stone stair",
            "handrail", "guardrail", "baluster", "handrail bracket", "扶手", "踏步"))
        {
            group = ObjectGroup.Excluded; category = "楼梯主体/扶手"; note = "默认排除，楼梯建议单独制作斜坡碰撞";
            return;
        }

        // Landings are horizontal platforms and can be checked individually.
        if (HasAny(n, "stair landing", "corner stair landing", "lower landing", "upper landing"))
        {
            group = ObjectGroup.Structural; kind = ColliderKind.Mesh;
            category = "楼梯平台"; note = "纳入候选，检查楼梯洞口";
            return;
        }

        // Explicit structural parts seen in the supplied museum FBX.
        if (HasAny(n, "wall", "inner pier", "recessed bay", "roof deck", "roof terrace",
            "roof promenade", "shop roof", "terrace", "floor slab", "floor", "ground slab",
            "concrete platform", "roof slab", "parapet", "backup intact", "intact"))
        {
            group = ObjectGroup.Structural;
            category = "建筑主体";
            note = "识别为墙体/楼板/屋顶/平台；生成前检查开口";
            // Keep mesh shape so wall openings and irregular outlines are not filled by a box.
            kind = ColliderKind.Mesh;
            return;
        }

        // Facade trim, rails, decorative panels, and generic shop fixtures stay in manual review.
        if (HasAny(n, "terracotta", "panel", "rail", "coping", "trim", "shop", "awning",
            "column", "post", "bracket", "sculpt", "plant", "tree", "lamp"))
        {
            group = ObjectGroup.ManualReview;
            category = "装饰/附属构件";
            note = "可能是装饰或局部结构，人工判断是否阻挡玩家";
            return;
        }

        // Unknown names are visible for manual review, never selected by default.
        group = ObjectGroup.ManualReview;
        category = "未识别";
        note = "请人工确认用途";
    }

    private static bool HasAny(string value, params string[] keys)
    {
        for (int i = 0; i < keys.Length; i++)
            if (value.Contains(keys[i])) return true;
        return false;
    }

    private void AddEntry(GameObject go, Mesh mesh, bool include, ColliderKind kind,
        ObjectGroup group, string category, string note, float maxDim)
    {
        entries.Add(new Entry
        {
            go = go, mesh = mesh, include = include, kind = kind,
            group = group, category = category, note = note, maxDimension = maxDim
        });

        if (group == ObjectGroup.Structural) structuralCount++;
        else if (group == ObjectGroup.ManualReview) manualCount++;
        else excludedCount++;
    }

    private static float GetMaxWorldDimension(MeshFilter mf)
    {
        Bounds b = mf.sharedMesh.bounds;
        Vector3 s = Vector3.Scale(b.size, mf.transform.lossyScale);
        return Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
    }

    private void SetGroup(ObjectGroup group, bool value)
    {
        foreach (Entry e in entries)
            if (e.group == group) e.include = value;
    }

    private void SetAll(bool value)
    {
        foreach (Entry e in entries) e.include = value;
    }

    private int CountSelected()
    {
        int count = 0;
        foreach (Entry e in entries)
            if (e.include && e.go != null && e.mesh != null) count++;
        return count;
    }

    private void Generate()
    {
        int count = CountSelected();
        if (count == 0) return;

        bool confirmed = EditorUtility.DisplayDialog(
            "确认生成碰撞体",
            "即将为 " + count + " 个物体添加 Collider。\n" +
            "楼板、平台和墙体的 Mesh Collider 会按原网格轮廓生成，但仍需在 Scene 视图检查门洞、楼梯口和破损开口。\n\n继续吗？",
            "生成", "取消");
        if (!confirmed) return;

        int generated = 0;
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Generate Building Colliders V2");

        foreach (Entry e in entries)
        {
            if (!e.include || e.go == null || e.mesh == null) continue;
            if (skipExistingColliders && e.go.GetComponent<Collider>() != null) continue;

            Collider collider;
            if (e.kind == ColliderKind.Box)
            {
                BoxCollider box = Undo.AddComponent<BoxCollider>(e.go);
                box.center = e.mesh.bounds.center;
                box.size = e.mesh.bounds.size;
                collider = box;
            }
            else
            {
                MeshCollider mc = Undo.AddComponent<MeshCollider>(e.go);
                mc.sharedMesh = e.mesh;
                mc.convex = false;
                collider = mc;
            }

            collider.name = GeneratedName;
            EditorUtility.SetDirty(e.go);
            generated++;
        }

        Undo.CollapseUndoOperations(undoGroup);
        if (root.scene.IsValid()) EditorSceneManager.MarkSceneDirty(root.scene);

        EditorUtility.DisplayDialog(
            "生成完成",
            "已生成 " + generated + " 个碰撞体。\n可使用 Ctrl+Z 撤销；也可使用“只清理本工具生成的碰撞体”。",
            "确定");
    }

    private void RemoveGenerated()
    {
        if (root == null) return;
        int removed = 0;

        bool confirmed = EditorUtility.DisplayDialog(
            "清理生成的碰撞体",
            "只删除本工具标记为 BCG_Generated 的 Collider，不会删除手动添加的碰撞体。确定继续吗？",
            "清理", "取消");
        if (!confirmed) return;

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Remove Generated Building Colliders");

        Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
        foreach (Collider c in colliders)
        {
            if (c != null && c.name == GeneratedName)
            {
                Undo.DestroyObjectImmediate(c);
                removed++;
            }
        }

        Undo.CollapseUndoOperations(undoGroup);
        if (root.scene.IsValid()) EditorSceneManager.MarkSceneDirty(root.scene);

        EditorUtility.DisplayDialog("清理完成", "已清理 " + removed + " 个本工具生成的碰撞体。", "确定");
    }
}
