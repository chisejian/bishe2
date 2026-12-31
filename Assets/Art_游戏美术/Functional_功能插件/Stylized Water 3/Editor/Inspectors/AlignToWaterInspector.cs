// Stylized Water 3 by Staggart Creations (http://staggart.xyz)
// COPYRIGHT PROTECTED UNDER THE UNITY ASSET STORE EULA (https://unity.com/legal/as-terms)
//    • Copying or referencing source code for the production of new asset store, or public, content is strictly prohibited!
//    • Uploading this file to a public repository will subject it to an automated DMCA takedown request.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using PrefabStageUtility = UnityEditor.SceneManagement.PrefabStageUtility;

namespace StylizedWater3
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(AlignToWater))]
    public class AlignToWaterInspector : Editor
    {
        AlignToWater script;

        SerializedProperty heightInterface;
        
        SerializedProperty followTarget;

        SerializedProperty surfaceSize;
        
        SerializedProperty heightOffset;
        SerializedProperty rollAmount;
        
        SerializedProperty rotation;
        SerializedProperty smoothing;
        
        private bool isRiver;
        private bool wavesEnabled;
        
        private string proSkinPrefix => EditorGUIUtility.isProSkin ? "d_" : "";
        
        private void OnEnable()
        {
            script = (AlignToWater)target;

            heightInterface = serializedObject.FindProperty("heightInterface");

            followTarget = serializedObject.FindProperty("followTarget");
            
            surfaceSize = serializedObject.FindProperty("surfaceSize");
            
            heightOffset = serializedObject.FindProperty("heightOffset");
            rollAmount = serializedObject.FindProperty("rollAmount");
            
            rotation = serializedObject.FindProperty("rotation");
            smoothing = serializedObject.FindProperty("smoothing");
            
            ValidateMaterial();
        }
        
        public override void OnInspectorGUI()
        {
            UI.DrawHeader();
            
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(EditorGUIUtility.labelWidth);
                AlignToWater.EnableInEditor =
                    GUILayout.Toggle(AlignToWater.EnableInEditor, new GUIContent(" 编辑模式运行（全局）", EditorGUIUtility.IconContent(
                        (AlignToWater.EnableInEditor ? "animationvisibilitytoggleon" : "animationvisibilitytoggleoff")).image), "Button");
            }
            
            EditorGUILayout.Space();

            serializedObject.Update();
            
            if (script.rigidbody)
            {
                EditorGUILayout.HelpBox("检测到刚体组件！注意，该组件并非基于物理模拟。" +
                                        "\n\n" +
                                        "物理模拟会被覆盖，位置与旋转将直接设置。" +
                                        "\nVertical forces applied to it will cause visible jittering.", MessageType.Warning);
            }

            EditorGUI.BeginChangeCheck();
            
            EditorGUILayout.PropertyField(heightInterface, new GUIContent("高度接口", heightInterface.tooltip));
            
            //UI.DrawNotification(isRiver, "Material has river mode enabled, buoyancy only works for flat water bodies", MessageType.Error);
            //UI.DrawNotification(!wavesEnabled && !isRiver, "Material used on the water object does not have waves enabled.", MessageType.Error);
            
            /*
            if (script.waterObject && script.waterObject.material)
            {
                UI.DrawNotification((script.waterObject.material.GetFloat("_WorldSpaceUV") == 0f), "材质必须使用世界空间投影 UV。", "修改", ()=> script.waterObject.material.SetFloat("_WorldSpaceUV", 1f), MessageType.Error);
            }
            */
            
            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(surfaceSize, new GUIContent("表面尺寸", surfaceSize.tooltip));
            
            EditorGUILayout.Space();
            
            EditorGUILayout.PropertyField(followTarget, new GUIContent("跟随目标", followTarget.tooltip));
            EditorGUILayout.PropertyField(heightOffset, new GUIContent("高度偏移", heightOffset.tooltip));
            EditorGUILayout.PropertyField(rollAmount, new GUIContent("滚转幅度", rollAmount.tooltip));
            
            EditorGUILayout.Separator();
            
            EditorGUILayout.PropertyField(rotation, new GUIContent("旋转", rotation.tooltip));
            EditorGUILayout.PropertyField(smoothing, new GUIContent("平滑", smoothing.tooltip));

            UI.DrawNotification(smoothing.floatValue == 0f && script.rigidbody, "需要平滑设置，以减少刚体抖动。", MessageType.Warning);

            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();

                ValidateMaterial();
            }
            
            UI.DrawFooter();
        }

        private void ValidateMaterial()
        {
            /*
            if (script.waterObject && script.waterObject.material)
            {
                if (script.waterObject.material != script.waterObject.meshRenderer.sharedMaterial) script.waterObject.material = script.waterObject.meshRenderer.sharedMaterial;
                
                wavesEnabled = WaveParameters.WavesEnabled(script.waterObject.material);
                isRiver = script.waterObject.material.IsKeywordEnabled(ShaderParams.Keywords.River);
            }
            */
        }
    }
}