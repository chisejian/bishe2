// Stylized Water 3 by Staggart Creations (http://staggart.xyz)
// COPYRIGHT PROTECTED UNDER THE UNITY ASSET STORE EULA (https://unity.com/legal/as-terms)
//    • Copying or referencing source code for the production of new asset store, or public, content is strictly prohibited!
//    • Uploading this file to a public repository will subject it to an automated DMCA takedown request.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace StylizedWater3
{
    [ExecuteAlways]
    [AddComponentMenu("Stylized Water 3/水体自定义时间")]
    public class SetCustomWaterTime : MonoBehaviour
    {
        public enum Mode
        {
            [InspectorName("无")]
            None,
            [InspectorName("定时更新")]
            Interval,
            [InspectorName("游戏时间")]
            Time,
            [InspectorName("编辑器时间")]
            EditorTime,
            [InspectorName("速度控制")]
            Speed,
            [InspectorName("系统时间（UTC）")]
            SystemTime,
            [InspectorName("自定义时间")]
            Custom
        }

        [InspectorName("时间模式")]
        public Mode mode = Mode.Custom;

        //Parameters for different modes
        [Min(0.02f)]
        [InspectorName("更新间隔")]
        public float interval = 0.2f;
        [InspectorName("速度")]
        public float speed = 0f;
        [Min(0f)]
        [InspectorName("自定义时间")]
        public float customTime = 0f;
        
        private float elapsedTime;
        private DateTime _startTime;
        
        private void OnEnable()
        {
            RenderPipelineManager.beginContextRendering += OnBeginFrame;
            
            _startTime = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, DateTime.UtcNow.Day, 0, 0, 0);
        }

        private void OnBeginFrame(ScriptableRenderContext context, List<Camera> cams)
        {
            SetTime();
        }

        private void SetTime()
        {
			#if UNITY_EDITOR
            if (mode == Mode.EditorTime)
            {
                WaterObject.CustomTime = (float)UnityEditor.EditorApplication.timeSinceStartup;
                return;
            }
			#endif
            
            if (mode == Mode.None)
            {
                ResetTime();
                return;
            }
            
            if (mode == Mode.Interval)
            {
                elapsedTime += Time.deltaTime;

                if (elapsedTime >= interval)
                {
                    elapsedTime = 0;

                    WaterObject.CustomTime = Time.time;
                }
            }
            else if (mode == Mode.Time)
            {
                WaterObject.CustomTime = Time.time;
            }
            else if (mode == Mode.Speed)
            {
                elapsedTime += Time.deltaTime * speed;
                WaterObject.CustomTime = elapsedTime;
            }
            else if (mode == Mode.SystemTime)
            {
                WaterObject.CustomTime = (float)(DateTime.UtcNow - _startTime).TotalMilliseconds * 0.001f;
            }
            else if (mode == Mode.Custom)
            {
                WaterObject.CustomTime = customTime;
            }
        }

        private void ResetTime()
        {
            elapsedTime = 0f;
            //Revert to using normal time
            WaterObject.CustomTime = -1;
        }
        
        private void OnDisable()
        {
            RenderPipelineManager.beginContextRendering -= OnBeginFrame;

            ResetTime();
        }
    }
    
    #if UNITY_EDITOR
    [CustomEditor(typeof(SetCustomWaterTime))]
    public class SetCustomWaterTimeEditor : Editor
    {
        private SerializedProperty mode;
        
        private SerializedProperty interval;
        private SerializedProperty speed;
        private SerializedProperty customTime;

        private void OnEnable()
        {
            mode = serializedObject.FindProperty("mode");
            interval = serializedObject.FindProperty("interval");
            speed = serializedObject.FindProperty("speed");
            customTime = serializedObject.FindProperty("customTime");
        }
        
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.PropertyField(mode);

            if (mode.intValue == (int)SetCustomWaterTime.Mode.Interval)
            { 
                EditorGUILayout.PropertyField(interval);
            }
            else if (mode.intValue == (int)SetCustomWaterTime.Mode.Speed)
            {
                EditorGUILayout.PropertyField(speed);
            }
            else if (mode.intValue == (int)SetCustomWaterTime.Mode.Custom)
            {
                EditorGUILayout.PropertyField(customTime);
            }
            
            if(WaterObject.CustomTime > 0 && mode.intValue != (int)SetCustomWaterTime.Mode.Custom) EditorGUILayout.HelpBox($"Time: {WaterObject.CustomTime}", MessageType.None);

            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
            }
        }
    }
    #endif
}