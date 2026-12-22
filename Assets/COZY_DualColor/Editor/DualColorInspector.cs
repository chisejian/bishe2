using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using Controller = Gafa.CozyDualColor.CozyDualColor;

namespace Gafa.CozyDualColor.Editor
{
    [CustomEditor(typeof(Controller))]
    public sealed class DualColorInspector : UnityEditor.Editor
    {
        int tab=2;
        static readonly string[] Names={"深夜","清晨","白天","傍晚"};
        static readonly string[] Prefix={"night.","dawn.","","dusk."};
        public override bool RequiresConstantRepaint()=>true;
        public override void OnInspectorGUI()
        {
            DualColorWindow.DrawEntry(null);
            DrawSettings();
        }
        internal void DrawSettings()
        {
            var c=(Controller)target;
            if(!c) return;
            bool active=EditorGUILayout.ToggleLeft("启用色彩增强",c.enabled);
            if(active!=c.enabled)
            {
                Undo.RecordObject(c,"开关色彩增强");
                c.enabled=active;
                EditorUtility.SetDirty(c);
                SceneView.RepaintAll();
            }
            serializedObject.Update();
            using(new EditorGUI.DisabledScope(!c.enabled))
            {
                if(c.SkySync) EditorGUILayout.LabelField("已同步 COZY 天空渐变条",EditorStyles.boldLabel);
                else
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("weatherSphere"),new GUIContent("备用天气球（自动）"));
                    EditorGUILayout.HelpBox(c.Minute>=0?"未检测到多色天空，使用 COZY 时钟。":c.ClockIssue+" 暂用白天参数。",MessageType.Warning);
                }
                int pct=Mathf.RoundToInt(c.Blend*100f);
                EditorGUILayout.LabelField($"当前  {Names[c.From]} {100-pct}%   /   {Names[(c.From+1)%4]} {pct}%",EditorStyles.wordWrappedLabel);
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("编辑参数组（不改变 COZY 时间）",EditorStyles.miniLabel);
                tab=GUILayout.Toolbar(tab,Names);
                string prefix=Prefix[tab];
                EditorGUILayout.PropertyField(serializedObject.FindProperty("syncFlatKit"),new GUIContent("FlatKit 统一受光（全时段）","需在 COZY 工具窗口安装 FlatKit 适配。关闭恢复原版受光。"));
                var grass=serializedObject.FindProperty("lightGrass");
                var lit=serializedObject.FindProperty(prefix+"lit");
                var shade=serializedObject.FindProperty(prefix+"shade");
                EditorGUILayout.Slider(lit,0,3,new GUIContent("受光色彩强度"));
                EditorGUILayout.Slider(serializedObject.FindProperty(prefix+"sunRetention"),0f,1f,new GUIContent("阴影中保留阳光色","0 关闭保色，1 最大保色。投影染色会在保色后叠加。"));
                EditorGUILayout.Slider(shade,0,3,new GUIContent("阴影色彩强度"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty(prefix+"shadowColor"),new GUIContent("投影颜色"));
                EditorGUILayout.Slider(serializedObject.FindProperty(prefix+"shadowTintStrength"),0f,1f,new GUIContent("投影染色强度"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty(prefix+"haloColor"),new GUIContent("边缘光晕颜色"));
                EditorGUILayout.Slider(serializedObject.FindProperty(prefix+"shadowHaloStrength"),0f,3f,new GUIContent("光晕强度"));
                EditorGUILayout.Slider(serializedObject.FindProperty(prefix+"haloWidth"),0.5f,12f,new GUIContent("光晕半径（像素）"));
                EditorGUILayout.Slider(serializedObject.FindProperty(prefix+"haloSoftness"),0f,1f,new GUIContent("光晕柔和度"));
                EditorGUILayout.LabelField("受光与阴影色彩强度为 1 时不增强。保色可单独关闭。受光调直射光，阴影调环境光与反射，投影染色和光晕需要真实阴影。",EditorStyles.wordWrappedMiniLabel);
                if(File.Exists("Packages/"+DualPatch.Package+"/"+DualPatch.GrassShader))
                    EditorGUILayout.PropertyField(grass,new GUIContent("Grass01 接收光照（全时段）"));
            }
            if(serializedObject.ApplyModifiedProperties())
            {
                c.Apply();
                EditorApplication.QueuePlayerLoopUpdate();
                SceneView.RepaintAll();
            }
            if(!File.Exists("Packages/"+DualPatch.Package+"/ShaderLibrary/Lighting.hlsl"))
                EditorGUILayout.HelpBox("请先在 Tools → COZY → 受光与阴影色彩 安装适配。",MessageType.Info);
            if(!c.gameObject.activeInHierarchy)EditorGUILayout.HelpBox("控制器所在物体未启用。",MessageType.Warning);
            if(c.gameObject.scene!=SceneManager.GetActiveScene())EditorGUILayout.HelpBox("仅活动场景的控制器生效。",MessageType.Info);
        }
    }
}
