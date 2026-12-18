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
        public override void OnInspectorGUI()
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
                var lit=serializedObject.FindProperty("lit");
                var shade=serializedObject.FindProperty("shade");
                var grass=serializedObject.FindProperty("lightGrass");
                EditorGUILayout.Slider(lit,0,3,new GUIContent("受光色彩强度"));
                EditorGUILayout.Slider(serializedObject.FindProperty("sunRetention"),0f,1f,new GUIContent("半影阳光保色","0 为旧版，1 最大保色。完全遮挡处保留阴影色。"));
                EditorGUILayout.Slider(shade,0,3,new GUIContent("阴影色彩强度"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("shadowColor"),new GUIContent("投影颜色"));
                EditorGUILayout.Slider(serializedObject.FindProperty("shadowTintStrength"),0f,1f,new GUIContent("投影染色强度"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("haloColor"),new GUIContent("边缘光晕颜色"));
                EditorGUILayout.Slider(serializedObject.FindProperty("shadowHaloStrength"),0f,3f,new GUIContent("光晕强度"));
                EditorGUILayout.Slider(serializedObject.FindProperty("haloWidth"),0.5f,12f,new GUIContent("光晕半径（像素）"));
                EditorGUILayout.Slider(serializedObject.FindProperty("haloSoftness"),0f,1f,new GUIContent("光晕柔和度"));
                EditorGUILayout.LabelField("1 为原始光色。受光调直射光，阴影调环境光与反射，投影染色和光晕需要真实阴影。",EditorStyles.wordWrappedMiniLabel);
                if(File.Exists("Packages/"+DualPatch.Package+"/"+DualPatch.GrassShader))
                    EditorGUILayout.PropertyField(grass,new GUIContent("Grass01 接收光照"));
                if(GUILayout.Button("两个滑杆恢复到 1")) {lit.floatValue=1;shade.floatValue=1;}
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
