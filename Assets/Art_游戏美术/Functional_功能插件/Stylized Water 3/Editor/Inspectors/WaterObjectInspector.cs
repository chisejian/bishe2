// Stylized Water 3 by Staggart Creations (http://staggart.xyz)
// COPYRIGHT PROTECTED UNDER THE UNITY ASSET STORE EULA (https://unity.com/legal/as-terms)
//    • Copying or referencing source code for the production of new asset store, or public, content is strictly prohibited!
//    • Uploading this file to a public repository will subject it to an automated DMCA takedown request.

using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
#if URP
using UnityEngine.Rendering.Universal;
#endif

namespace StylizedWater3
{
    [CustomEditor(typeof(WaterObject))]
    [CanEditMultipleObjects]
    public class WaterObjectInspector : Editor
    {
        private WaterObject component;

        private SerializedProperty material;
        private SerializedProperty meshFilter;
        private SerializedProperty meshRenderer;
        
        private bool depthTextureRequired;
        private bool opaqueTextureRequired;

        private bool showInstances
        {
            get => SessionState.GetBool("WATEROBJECT_SHOW_INSTANCES", false);
            set => SessionState.SetBool("WATEROBJECT_SHOW_INSTANCES", value);
        }
        
        private Texture icon;
        
        private void OnEnable()
        {
            component = (WaterObject)target;

            icon = Resources.Load<Texture>("water-object-icon");
            
            material = serializedObject.FindProperty("material");
            meshFilter = serializedObject.FindProperty("meshFilter");
            meshRenderer = serializedObject.FindProperty("meshRenderer");

            CheckMaterial();
        }

        private void CheckMaterial()
        {
            #if URP
            if (UniversalRenderPipeline.asset == null || component.material == null) return;

            depthTextureRequired = UniversalRenderPipeline.asset.supportsCameraDepthTexture == false && component.material.GetFloat("_DisableDepthTexture") == 0f;
            opaqueTextureRequired = UniversalRenderPipeline.asset.supportsCameraOpaqueTexture == false && component.material.GetFloat("_RefractionOn") == 1f;
            #endif
        }
        
        public override void OnInspectorGUI()
        {
            #if URP
            if (UniversalRenderPipeline.asset)
            {
                UI.DrawNotification(
                    depthTextureRequired,
                    "水体材质需要深度纹理，但当前已禁用。",
                    "启用",
                    () =>
                    {
                        StylizedWaterEditor.EnableDepthTexture();
                        CheckMaterial();
                    },
                    MessageType.Error);
                
                UI.DrawNotification(
                    opaqueTextureRequired,
                    "水体材质需要不透明纹理，但当前已禁用。",
                    "启用",
                    () =>
                    {
                        StylizedWaterEditor.EnableOpaqueTexture();
                        CheckMaterial();
                    },
                    MessageType.Error);
            }
            #endif
            
            EditorGUILayout.HelpBox("此组件让其他脚本能够识别并查找水体。", MessageType.None);


            UI.DrawNotification(component.gameObject.layer != LayerMask.NameToLayer("Water"), "物体不在 Water 图层，无法用于高度回读。", "修复", () =>
            {
                component.gameObject.layer = LayerMask.NameToLayer("Water");
            }, MessageType.Warning);
            
            EditorGUILayout.LabelField("引用（只读）", EditorStyles.boldLabel);
            
            EditorGUI.BeginDisabledGroup(true);
            {
                EditorGUILayout.PropertyField(material, new GUIContent("材质", material.tooltip));
                EditorGUILayout.PropertyField(meshFilter, new GUIContent("网格过滤器", meshFilter.tooltip));
                EditorGUILayout.PropertyField(meshRenderer, new GUIContent("网格渲染器", meshRenderer.tooltip));
            }
            EditorGUI.EndDisabledGroup();

            //In case the material was changed on the attached Mesh Renderer, reflect the change
            foreach (Object currentTarget in targets)
            {
                WaterObject water = (WaterObject)currentTarget;
                water.FetchWaterMaterial();
            }

            if (WaterObject.Instances.Count > 1)
            {
                EditorGUILayout.Space();
                
                showInstances = EditorGUILayout.BeginFoldoutHeaderGroup(showInstances, $"实例（{WaterObject.Instances.Count}）");

                if (showInstances)
                {
                    this.Repaint();

                    using (new EditorGUILayout.VerticalScope(EditorStyles.textArea))
                    {
                        foreach (WaterObject obj in WaterObject.Instances)
                        {
                            var rect = EditorGUILayout.BeginHorizontal(EditorStyles.miniLabel);

                            if (rect.Contains(Event.current.mousePosition))
                            {
                                EditorGUIUtility.AddCursorRect(new Rect(Event.current.mousePosition.x, Event.current.mousePosition.y, 27, 27), MouseCursor.Link);
                                EditorGUI.DrawRect(rect, Color.gray * (EditorGUIUtility.isProSkin ? 0.66f : 0.20f));
                            }

                            if (GUILayout.Button(new GUIContent(" " + obj.name, icon), EditorStyles.miniLabel, GUILayout.Height(20f)))
                            {
                                EditorGUIUtility.PingObject(obj);
                                Selection.activeGameObject = obj.gameObject;
                            }
                            EditorGUILayout.EndHorizontal();
                        }
                    }
                }
                EditorGUILayout.EndFoldoutHeaderGroup();
            }
        }
    }
}