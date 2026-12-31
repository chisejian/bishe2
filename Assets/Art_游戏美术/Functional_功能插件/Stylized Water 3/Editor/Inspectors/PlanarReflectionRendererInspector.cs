// Stylized Water 3 by Staggart Creations (http://staggart.xyz)
// COPYRIGHT PROTECTED UNDER THE UNITY ASSET STORE EULA (https://unity.com/legal/as-terms)
//    • Copying or referencing source code for the production of new asset store, or public, content is strictly prohibited!
//    • Uploading this file to a public repository will subject it to an automated DMCA takedown request.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;

namespace StylizedWater3
{
    [CustomEditor(typeof(PlanarReflectionRenderer))]
    public class PlanarReflectionRendererInspector : Editor
    {
        private PlanarReflectionRenderer renderer;
        
        //Rendering
        private SerializedProperty rotatable;
        private SerializedProperty cullingMask;
        private SerializedProperty rendererIndex;
        private SerializedProperty offset;
        private SerializedProperty includeSkybox;
        private SerializedProperty enableFog;
        private SerializedProperty enableInSceneView;
        
        //Quality
        private SerializedProperty renderShadows;
        private SerializedProperty renderScale;
        private SerializedProperty maximumLODLevel;
        
        private SerializedProperty waterObjects;
        private SerializedProperty moveWithTransform;

        private Bounds curBounds;
        private bool waterLayerError;
        private bool gpuOcclusionCulling;

        private bool previewReflection
        {
            get => EditorPrefs.GetBool("SWS2_PREVIEW_REFLECTION_ENABLED", true);
            set => EditorPrefs.SetBool("SWS2_PREVIEW_REFLECTION_ENABLED", value);
        }
        private RenderTexture previewTexture;

#if URP
        private void OnEnable()
        {
            PipelineUtilities.RefreshRendererList();
            
            renderer = (PlanarReflectionRenderer)target;

            rotatable = serializedObject.FindProperty("rotatable");
            cullingMask = serializedObject.FindProperty("cullingMask");
            rendererIndex = serializedObject.FindProperty("rendererIndex");
            offset = serializedObject.FindProperty("offset");
            includeSkybox = serializedObject.FindProperty("includeSkybox");
            enableFog = serializedObject.FindProperty("enableFog");
            enableInSceneView = serializedObject.FindProperty("enableInSceneView");
            renderShadows = serializedObject.FindProperty("renderShadows");
            renderScale = serializedObject.FindProperty("renderScale");
            maximumLODLevel = serializedObject.FindProperty("maximumLODLevel");
            waterObjects = serializedObject.FindProperty("waterObjects");
            moveWithTransform = serializedObject.FindProperty("moveWithTransform");
            
            if (renderer.waterObjects.Count == 0 && WaterObject.Instances.Count == 1)
            {
                renderer.waterObjects.Add(WaterObject.Instances[0]);
                renderer.RecalculateBounds();
                renderer.EnableMaterialReflectionSampling();
                
                EditorUtility.SetDirty(target);
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }

            ValidateWaterObjectLayer();

            curBounds = renderer.CalculateBounds();
            gpuOcclusionCulling = UniversalRenderPipeline.asset.gpuResidentDrawerEnableOcclusionCullingInCameras;

            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        }

        private Camera currentCamera;
        private string currentCameraName;
        private bool waterObjectsVisible;
        
        private void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (!previewReflection) return;

            if (renderer.InvalidContext(camera)) return;

            currentCamera = camera;
            
            waterObjectsVisible = renderer.WaterObjectsVisible(currentCamera);
            
            previewTexture = renderer.TryGetReflectionTexture(currentCamera);
            currentCameraName = currentCamera.name;
        }
        
        private void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
        }
#endif

        public override void OnInspectorGUI()
        {
#if !URP
            UI.DrawNotification("未安装通用渲染管线（URP）v" + AssetInfo.MIN_URP_VERSION + " 或更高版本。", MessageType.Error);
#else
            UI.DrawHeader();

            if (ShaderUtil.anythingCompiling)
            {
                EditorGUILayout.HelpBox("着色器编译期间暂时暂停渲染。", MessageType.Info);
            }
            
            UI.DrawNotification(gpuOcclusionCulling, "GPU 遮挡剔除已开启，可能使部分物体不出现在反射中。", MessageType.Warning);
            
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(EditorGUIUtility.labelWidth);
                previewReflection =
                    GUILayout.Toggle(previewReflection, new GUIContent("  预览反射", EditorGUIUtility.IconContent(
                        (previewReflection ? "animationvisibilitytoggleon" : "animationvisibilitytoggleoff")).image), "Button");
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(EditorGUIUtility.labelWidth);
                EditorGUILayout.LabelField("状态： " + (waterObjectsVisible && currentCamera ? $"正在渲染（摄像机：{currentCamera.name}）" : "未渲染（没有摄像机看到水体）"), EditorStyles.miniLabel);
            }
            
            UI.DrawNotification(PipelineUtilities.VREnabled(), "不支持 VR 渲染。", MessageType.Error);
            
            UI.DrawNotification(PlanarReflectionRenderer.AllowReflections == false, "反射已被外部脚本全局禁用。", MessageType.Warning);
            
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            
            EditorGUILayout.LabelField("渲染", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            UI.DrawRendererProperty(rendererIndex);
            if (EditorGUI.EndChangeCheck())
            {
                renderer.SetRendererIndex(rendererIndex.intValue);
            }
            
            //Default renderer
            if (rendererIndex.intValue == 0)
            {
                UI.DrawNotification("\n" +
                                        "强烈建议不要使用默认渲染器进行平面反射。" +
                                        "\n\n大部分渲染功能（如第三方后期效果）也会用于反射渲染。" +
                                        "\n\n这可能造成渲染瑕疵并影响整体性能。" +
                                        "\n", MessageType.Warning);
                
                //If there are no other renderers to assign, suggest to auto-create one
                UI.DrawNotification(PipelineUtilities.rendererIndexList.Length <= 2, "强烈建议创建一个独立的空渲染器。", "创建并分配", CreateRenderer, MessageType.None);
                
                EditorGUILayout.Space();
            }
            
            EditorGUILayout.PropertyField(cullingMask, new GUIContent("剔除遮罩", cullingMask.tooltip));
            
            EditorGUILayout.PropertyField(includeSkybox, new GUIContent("包含天空盒", includeSkybox.tooltip));
            EditorGUILayout.PropertyField(enableFog, new GUIContent("启用雾效", enableFog.tooltip));
			if(enableFog.boolValue) EditorGUILayout.HelpBox("Unity 内置雾效不支持斜向投影，高大物体或较大的三角面可能出现错误雾效。", MessageType.Warning);
            EditorGUILayout.PropertyField(enableInSceneView, new GUIContent("场景视图中启用", enableInSceneView.tooltip));
            
            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(rotatable, new GUIContent("允许旋转", rotatable.tooltip));
            EditorGUILayout.PropertyField(offset, new GUIContent("偏移", offset.tooltip));
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("质量", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(renderShadows, new GUIContent("渲染阴影", renderShadows.tooltip));
            if (EditorGUI.EndChangeCheck())
            {
                renderer.ToggleShadows(renderShadows.boolValue);
            }
            EditorGUILayout.PropertyField(renderScale, new GUIContent("渲染比例", renderScale.tooltip));
            EditorGUILayout.PropertyField(maximumLODLevel, new GUIContent("最大 LOD 级别", maximumLODLevel.tooltip));
            
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("目标水体对象", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(moveWithTransform, new GUIContent("边界随 Transform 移动", moveWithTransform.tooltip));

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(waterObjects, new GUIContent("水体对象", waterObjects.tooltip));
            if (EditorGUI.EndChangeCheck())
            {
                curBounds = renderer.CalculateBounds();
            }
            
            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
            }
            
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if(GUILayout.Button(new GUIContent("自动查找", "自动分配当前场景中的所有启用水体对象。"), EditorStyles.miniButton))
                {
                    renderer.waterObjects = new List<WaterObject>(WaterObject.Instances);
 
                    renderer.RecalculateBounds();
                    curBounds = renderer.bounds;
                    renderer.EnableMaterialReflectionSampling();

                    ValidateWaterObjectLayer();
                    
                    EditorUtility.SetDirty(target);
                }
                if(GUILayout.Button("清空", EditorStyles.miniButton))
                {
                    renderer.ToggleMaterialReflectionSampling(false);
                    renderer.waterObjects.Clear();
                    renderer.RecalculateBounds();
                    
                    EditorUtility.SetDirty(target);
                }
            }
            
            if (renderer.waterObjects != null)
            {
                UI.DrawNotification(renderer.waterObjects.Count == 0, "至少指定一个水体对象。", MessageType.Info);
                
                if (renderer.waterObjects.Count > 0)
                {
                    UI.DrawNotification(curBounds.size != renderer.bounds.size || (moveWithTransform.boolValue == false && curBounds.center != renderer.bounds.center), "水体对象已更改或移动，需要重新计算边界。", "重新计算",() => RecalculateBounds(), MessageType.Error);
                }
                
                UI.DrawNotification(waterLayerError, "有水体不在 Water 图层，这可能导致递归反射。", "修复", () => SetObjectsOnWaterLayer(), MessageType.Error);
            }

#endif
            
            UI.DrawFooter();
        }
        
#if URP

        private void CreateRenderer()
        {
            int index = -1;
            string path = "";

            PipelineUtilities.CreateAndAssignNewRenderer(out index, out path);

            if (index >= 0)
            {
                rendererIndex.intValue = index;

                serializedObject.ApplyModifiedProperties();
                serializedObject.Update();
                
                renderer.SetRendererIndex(rendererIndex.intValue);

                if (path != string.Empty)
                {
                    Debug.Log("New renderer created at path <i>" + path + "</i>");
                }
            }
        }
        
        public override bool HasPreviewGUI()
        {
            return previewReflection && previewTexture;
        }
        
        public override bool RequiresConstantRepaint()
        {
            return HasPreviewGUI();
        }

        public override GUIContent GetPreviewTitle()
        {
            return currentCamera ? new GUIContent(currentCameraName + " 反射") : new GUIContent("反射");
        }

        public override void OnPreviewSettings()
        {
            if (HasPreviewGUI() == false) return;

            GUILayout.Label($"分辨率（{previewTexture.width}×{previewTexture.height}）");
        }

        private bool drawAlpha;

        public override void OnPreviewGUI(Rect r, GUIStyle background)
        {
            if (drawAlpha)
            {
                EditorGUI.DrawTextureAlpha(r, previewTexture, ScaleMode.ScaleToFit);
            }
            else
            {
                GUI.DrawTexture(r, previewTexture, ScaleMode.ScaleToFit, false);
            }
            
            Rect btnRect = r;
            btnRect.x += 10f;
            btnRect.y += 10f;
            btnRect.width = 150f;
            btnRect.height = 20f;

            drawAlpha = GUI.Toggle(btnRect, drawAlpha, new GUIContent(" Alpha 通道"));
        }

        private void ValidateWaterObjectLayer()
        {
            if (renderer.waterObjects == null) return;

            waterLayerError = false;
            int layerID = LayerMask.NameToLayer("Water");

            foreach (WaterObject obj in renderer.waterObjects)
            {
                //Is not on "Water" layer?
                if (obj.gameObject.layer != layerID)
                {
                    waterLayerError = true;
                    return;
                }
            }
        }

        private void SetObjectsOnWaterLayer()
        {
            int layerID = LayerMask.NameToLayer("Water");

            foreach (WaterObject obj in renderer.waterObjects)
            {
                //Is not on "Water" layer?
                if (obj.gameObject.layer != layerID)
                {
                    obj.gameObject.layer = layerID;
                    EditorUtility.SetDirty(obj);
                }
            }
            
            waterLayerError = false;
        }
    #endif

        private void RecalculateBounds()
        {
#if URP
            renderer.RecalculateBounds();
            curBounds = renderer.bounds;
            EditorUtility.SetDirty(target);
#endif
        }
    }
}
