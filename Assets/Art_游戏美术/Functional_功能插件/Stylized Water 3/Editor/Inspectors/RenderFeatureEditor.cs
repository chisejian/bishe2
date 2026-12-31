// Stylized Water 3 by Staggart Creations (http://staggart.xyz)
// COPYRIGHT PROTECTED UNDER THE UNITY ASSET STORE EULA (https://unity.com/legal/as-terms)
//    • Copying or referencing source code for the production of new asset store, or public, content is strictly prohibited!
//    • Uploading this file to a public repository will subject it to an automated DMCA takedown request.

#if URP
using System;
using UnityEditor;
using UnityEngine;

namespace StylizedWater3
{
    [CustomEditor(typeof(StylizedWaterRenderFeature))]
    public partial class RenderFeatureEditor : Editor
    {
        private StylizedWaterRenderFeature renderFeature;
        
        private SerializedProperty screenSpaceReflectionSettings;
        
        private SerializedProperty allowDirectionalCaustics;
        private SerializedProperty enableDepthPrePass;
        
        private SerializedProperty heightPrePassSettings;
        private SerializedProperty terrainHeightPrePassSettings;

        private void OnEnable()
        {
            renderFeature = (StylizedWaterRenderFeature)target;
            
            screenSpaceReflectionSettings = serializedObject.FindProperty("screenSpaceReflectionSettings");
            
            allowDirectionalCaustics = serializedObject.FindProperty("allowDirectionalCaustics");
            enableDepthPrePass = serializedObject.FindProperty("enableDepthPrePass");
            
            heightPrePassSettings = serializedObject.FindProperty("heightPrePassSettings");
            #if SWS_DEV
            terrainHeightPrePassSettings = serializedObject.FindProperty("terrainHeightPrePassSettings");
            #endif

            EnableFlowMapEditor();
            DynamicEffectsOnEnable();
            UnderwaterRenderingOnEnable();
        }
        
        public override void OnInspectorGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"版本 {AssetInfo.INSTALLED_VERSION}", EditorStyles.miniLabel);

                if (GUILayout.Button(new GUIContent(" 使用文档", EditorGUIUtility.FindTexture("_Help"))))
                {
                    Application.OpenURL(AssetInfo.DOC_URL);
                }
                if (GUILayout.Button(new GUIContent(" 调试器", EditorGUIUtility.IconContent("Profiler.Rendering").image, "检查渲染缓冲区输出。")))
                {
                    RenderTargetDebuggerWindow.Open();
                }
                
            }
            EditorGUILayout.Space();
            
            UI.DrawNotification(PipelineUtilities.RenderGraphEnabled() == false, "渲染图未开启，此渲染功能无法正常工作。", "启用", () =>
            {
                PipelineUtilities.SetRenderGraphCompatibilityMode(false);
            }, MessageType.Error);

            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            
            UI.DrawNotification(renderFeature.heightReadbackCS == null, "渲染功能未指定计算着色器。请勿在运行模式中添加渲染功能！", "尝试修复", () =>
            {
                renderFeature.VerifyReferences();
            }, MessageType.Error);

            EditorGUILayout.PropertyField(allowDirectionalCaustics, new GUIContent("允许方向光焦散", allowDirectionalCaustics.tooltip));
            EditorGUILayout.PropertyField(enableDepthPrePass, new GUIContent("启用深度预通道", enableDepthPrePass.tooltip));
            
            EditorGUILayout.Space();
            
            UI.ChineseNestedPropertyField(screenSpaceReflectionSettings);

            if (renderFeature.screenSpaceReflectionSettings.reflectEverything && screenSpaceReflectionSettings.isExpanded)
            {
                UI.DrawNotification("启用后将跳过失败的反射射线过滤。" +
                                    "\n\n可能出现反射瑕疵！", MessageType.Warning);
            }
            
            EditorGUILayout.Space();
            
            UI.ChineseNestedPropertyField(heightPrePassSettings);
            if (heightPrePassSettings.isExpanded)
            {
                HeightPrePass.Settings settings = ((StylizedWaterRenderFeature)target).heightPrePassSettings;

                string statsText = "";
                
                statsText += $"当前分辨率：{PlanarProjection.CalculateResolution(settings.range, settings.cellsPerUnit, 16, settings.maxResolution)}px\n";

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(EditorGUIUtility.labelWidth);
                    EditorGUILayout.HelpBox(statsText, MessageType.None);
                }
                
                EditorGUILayout.HelpBox("将 Water 图层上所有水体的高度（包含位移）预渲染到缓冲区，使其他着色器可读取这些信息。" +
                                        "\n\n可在 Height.hlsl 着色器库查看 API，或在 Shader Graph 中使用 Sample Water Height 子图。" +
                                        "\n\n此项面向高级用户，水面贴花和 GPU 异步高度回读 API 会使用它。", MessageType.Info);
                if (HeightQuerySystem.RequiresHeightPrepass)
                {
                    EditorGUILayout.HelpBox("当前脚本正在进行高度查询，因此已强制开启高度预通道。", MessageType.Warning);
                }
            }
            
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("GPU 高度查询", EditorStyles.boldLabel);
            HeightQuerySystem.DISABLE_IN_EDIT_MODE = EditorGUILayout.Toggle("编辑模式强制禁用", HeightQuerySystem.DISABLE_IN_EDIT_MODE);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("");

                if (GUILayout.Button(new GUIContent(" 查看查询", EditorGUIUtility.FindTexture("_Help"))))
                {
                    HeightQuerySystemEditor.HeightQueryInspector.Open();
                }
            }
            
            #if SWS_DEV
            EditorGUILayout.Space();

            UI.ChineseNestedPropertyField(terrainHeightPrePassSettings);
            #endif
            EditorGUILayout.Space();

            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
            }
            
            DrawFlowMapEditor();
            DynamicEffectsOnInspectorGUI();
            UnderwaterRenderingOnInspectorGUI();
            
            UI.DrawFooter();
        }

        partial void EnableFlowMapEditor();
        partial void DrawFlowMapEditor();
        
        partial void DynamicEffectsOnEnable();
        partial void DynamicEffectsOnInspectorGUI();
        
        partial void UnderwaterRenderingOnEnable();
        partial void UnderwaterRenderingOnInspectorGUI();
    }
}
#endif