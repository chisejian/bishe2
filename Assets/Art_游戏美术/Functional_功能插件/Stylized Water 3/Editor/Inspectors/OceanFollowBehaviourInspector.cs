// Stylized Water 3 by Staggart Creations (http://staggart.xyz)
// COPYRIGHT PROTECTED UNDER THE UNITY ASSET STORE EULA (https://unity.com/legal/as-terms)
//   • Copying or referencing source code for the production of new asset store, or public, content is strictly prohibited!
//   • Uploading this file to a public repository will subject it to an automated DMCA takedown request.

using System;
using UnityEditor;
using UnityEngine;

namespace StylizedWater3
{
    [CustomEditor(typeof(OceanFollowBehaviour))]
    public class OceanFollowBehaviourInspector : Editor
    {
        private SerializedProperty material;
        private SerializedProperty enableInEditMode;
        private SerializedProperty followTarget;

        private bool isvalidSetup;
        
        private void OnEnable()
        {
            material = serializedObject.FindProperty("material");
            enableInEditMode = serializedObject.FindProperty("enableInEditMode");
            followTarget = serializedObject.FindProperty("followTarget");

            isvalidSetup = ((OceanFollowBehaviour)target).InvalidSetup();
        }

        private bool materialChanged;
        
        public override void OnInspectorGUI()
        {
            UI.DrawHeader();

            serializedObject.Update();
            
            UI.DrawNotification(isvalidSetup, "此组件配置无效，一个或多个引用已丢失。" +
                                              "\n\nThis component must not be added manually." +
                                              "\n\nInstead go to GameObject->3D Object->Water->Ocean to create an ocean", 
                MessageType.Error);
            
            EditorGUI.BeginChangeCheck();
            
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(EditorGUIUtility.labelWidth);
                OceanFollowBehaviour.ShowWireFrame = GUILayout.Toggle(OceanFollowBehaviour.ShowWireFrame, new GUIContent("  显示线框", EditorGUIUtility.IconContent((OceanFollowBehaviour.ShowWireFrame ? "animationvisibilitytoggleon" : "animationvisibilitytoggleoff")).image), "Button");
            }
            
            EditorGUILayout.Separator();
            
            using (new EditorGUILayout.HorizontalScope())
            {
                materialChanged = false;
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(material, new GUIContent("材质", material.tooltip));

                if (EditorGUI.EndChangeCheck()) materialChanged = true;
                
                EditorGUI.BeginDisabledGroup(material.objectReferenceValue == null);
                if (GUILayout.Button("编辑", EditorStyles.miniButton, GUILayout.Width(50f)))
                {
                    Selection.activeObject = material.objectReferenceValue;
                    //StylizedWaterEditor.PopUpMaterialEditor.Create(material.objectReferenceValue);
                }
                EditorGUI.EndDisabledGroup();
            }
            EditorGUILayout.Separator();
            
            EditorGUILayout.PropertyField(enableInEditMode, new GUIContent("编辑模式中启用", enableInEditMode.tooltip));
            EditorGUILayout.PropertyField(followTarget, new GUIContent("跟随目标", followTarget.tooltip));
            if (followTarget.objectReferenceValue == null)
            {
                EditorGUILayout.HelpBox("未指定目标，将自动跟随当前渲染的摄像机。", MessageType.Info);
            }

            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();

                if (materialChanged)
                {
                    OceanFollowBehaviour component = (OceanFollowBehaviour)target;
                    component.ApplyMaterial();
                }
            }
            
            UI.DrawFooter();
        }
    }
}