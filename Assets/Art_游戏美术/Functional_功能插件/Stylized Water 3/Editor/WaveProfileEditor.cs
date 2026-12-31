// Stylized Water 3 by Staggart Creations (http://staggart.xyz)
// COPYRIGHT PROTECTED UNDER THE UNITY ASSET STORE EULA (https://unity.com/legal/as-terms)
//    • Copying or referencing source code for the production of new asset store, or public, content is strictly prohibited!
//    • Uploading this file to a public repository will subject it to an automated DMCA takedown request.

using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace StylizedWater3
{
    [CustomEditor(typeof(WaveProfile))]
    public class WaveProfileEditor: Editor
    {
        private SerializedProperty amplitudeMultiplier;
        private SerializedProperty waveLengthMultiplier;
        private SerializedProperty steepnessMultiplier;
        
        private SerializedProperty waveLengthCurve;
        private SerializedProperty amplitudeCurve;
        private SerializedProperty steepnessCurve;
        private SerializedProperty steepnessClamping;
        
        private SerializedProperty layers;
        
        public void OnEnable()
        {
            amplitudeMultiplier = serializedObject.FindProperty("amplitudeMultiplier");
            waveLengthMultiplier = serializedObject.FindProperty("waveLengthMultiplier");
            steepnessMultiplier = serializedObject.FindProperty("steepnessMultiplier");
            
            waveLengthCurve = serializedObject.FindProperty("waveLengthCurve");
            amplitudeCurve = serializedObject.FindProperty("amplitudeCurve");
            steepnessCurve = serializedObject.FindProperty("steepnessCurve");
            steepnessClamping = serializedObject.FindProperty("steepnessClamping");

            layers = serializedObject.FindProperty("layers");
        }
        
        private string iconPrefix => EditorGUIUtility.isProSkin ? "d_" : "";
        private bool expandLayers = true;

        public override void OnInspectorGUI()
        {
            UI.DrawHeader();
            
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();

            WaveProfile instance = (WaveProfile)target;

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();         
                UI.ExpandTooltips = GUILayout.Toggle(UI.ExpandTooltips, new GUIContent(" 显示/隐藏详细说明", EditorGUIUtility.IconContent(UI.iconPrefix + (UI.ExpandTooltips ? "animationvisibilitytoggleon" : "animationvisibilitytoggleoff")).image), "Button");
            }
            
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("倍率", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                UI.PropertyField(waveLengthMultiplier);
                if (GUILayout.Button("应用", EditorStyles.miniButton))
                {
                    for (int i = 0; i < layers.arraySize; i++)
                    {
                        SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                        SerializedProperty waveLength = layer.FindPropertyRelative("waveLength");

                        waveLength.floatValue *= waveLengthMultiplier.floatValue;
                    }
                    waveLengthMultiplier.floatValue = 1f;
                }
            }
            
            using (new EditorGUILayout.HorizontalScope())
            {
                UI.PropertyField(amplitudeMultiplier);
                if (GUILayout.Button("应用", EditorStyles.miniButton))
                {
                    for (int i = 0; i < layers.arraySize; i++)
                    {
                        SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                        SerializedProperty amp = layer.FindPropertyRelative("amplitude");

                        amp.floatValue *= amplitudeMultiplier.floatValue;
                    }
                    amplitudeMultiplier.floatValue = 1f;
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                UI.PropertyField(steepnessMultiplier);
                if (GUILayout.Button("应用", EditorStyles.miniButton))
                {
                    for (int i = 0; i < layers.arraySize; i++)
                    {
                        SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                        SerializedProperty steepness = layer.FindPropertyRelative("steepness");

                        steepness.floatValue *= steepnessMultiplier.floatValue;
                    }
                    steepnessMultiplier.floatValue = 1f;
                }
            }

            UI.PropertyField(waveLengthCurve);
            UI.PropertyField(amplitudeCurve);
            UI.PropertyField(steepnessCurve);
            
            EditorGUILayout.Space();
            UI.PropertyField(steepnessClamping);

            EditorGUILayout.Space();

            if (GUILayout.Button("打开程序化编辑器"))
            {
                WizardWindow window = EditorWindow.CreateWindow<WizardWindow>("波浪创建向导");
                window.target = instance;
                window.Show();
            }
            
            EditorGUILayout.Space();
            
            expandLayers = EditorGUILayout.BeginFoldoutHeaderGroup(expandLayers, $"波浪层（{layers.arraySize}）");

            if (expandLayers)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(EditorGUIUtility.labelWidth);
                    
                    if (GUILayout.Button("全部启用", EditorStyles.miniButtonLeft))
                    {
                        SetEnabledStateForAllLayers(true);
                    }
                    if (GUILayout.Button("全部禁用", EditorStyles.miniButtonRight))
                    {
                        SetEnabledStateForAllLayers(false);
                    }
                }

                for (int i = 0; i < layers.arraySize; i++)
                {
                    SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                    SerializedProperty enabled = layer.FindPropertyRelative("enabled");

                    using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
                    {
                        enabled.boolValue = EditorGUILayout.ToggleLeft($" 波浪层 #{i+1}", enabled.boolValue, EditorStyles.boldLabel);

                        if (GUILayout.Button(new GUIContent("", EditorGUIUtility.IconContent("d_TreeEditor.Trash").image, "移除"), EditorStyles.miniButtonRight, GUILayout.MaxWidth(50f)))
                        {
                            layers.DeleteArrayElementAtIndex(i);
                            break;
                        }
                    }

                    if (enabled.boolValue)
                    {
                        using (new EditorGUILayout.VerticalScope())
                        {
                            EditorGUILayout.Space(1f);
                            EditorGUI.indentLevel++;

                            UI.PropertyField(layer.FindPropertyRelative("waveLength"));
                            UI.PropertyField(layer.FindPropertyRelative("amplitude"));
                            UI.PropertyField(layer.FindPropertyRelative("steepness"));

                            EditorGUILayout.Space();

                            SerializedProperty mode = layer.FindPropertyRelative("mode");
                            UI.PropertyField(mode);

                            if (mode.intValue == (int)WaveProfile.Wave.Mode.Directional)
                            {
                                UI.PropertyField(layer.FindPropertyRelative("direction"));
                            }
                            else
                            {
                                UI.PropertyField(layer.FindPropertyRelative("origin"));
                            }

                            EditorGUI.indentLevel--;
                            EditorGUILayout.Space(10f);

                        }
                    }
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                
                if (GUILayout.Button(new GUIContent("添加", EditorGUIUtility.IconContent(iconPrefix + "Toolbar Plus").image, "添加新项"), GUILayout.Width(60f)))
                {
                    layers.InsertArrayElementAtIndex(layers.arraySize);
                    
                    SerializedProperty layer = layers.GetArrayElementAtIndex(layers.arraySize-1);
                    layer.FindPropertyRelative("waveLength").floatValue -= 1;
                    layer.FindPropertyRelative("direction").floatValue -= 45;
                }
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
            
            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();

                instance.UpdateShaderParameters();
                
                instance.RecalculateAverages();
            }
            
            /*
            EditorGUILayout.LabelField("平均陡峭度： " + instance.averageSteepness);
            EditorGUILayout.LabelField("平均振幅： " + instance.averageAmplitude);

            if (instance.shaderParametersLUT)
            {
                Rect r = EditorGUILayout.GetControlRect();
                //r.width = 8 * 4;
                //r.height = r.width * (2f / layers.arraySize);
                r.height *= 2f;
                EditorGUI.DrawPreviewTexture(r, instance.shaderParametersLUT);
                //GUI.DrawTexture(r, instance.shaderParametersLUT);
            }
            */
        }

        private void SetEnabledStateForAllLayers(bool state)
        {
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            
            for (int i = 0; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                SerializedProperty enabled = layer.FindPropertyRelative("enabled");

                enabled.boolValue = state;
            }
            
            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
            }
        }

        //Handles correct behaviour when double-clicking an asset assigned to a field
        //Otherwise the OS prompts to open it
        [UnityEditor.Callbacks.OnOpenAsset]
#if UNITY_6000_4_OR_NEWER
        public static bool OnOpenAsset(EntityId instanceID, int line)
#else
        public static bool OnOpenAsset(int instanceID, int line)
#endif
        {
            #if UNITY_6000_3_OR_NEWER
            Object target = EditorUtility.EntityIdToObject(instanceID);
            EntityId id = (EntityId)instanceID;
            #else
            Object target = EditorUtility.InstanceIDToObject(instanceID);
            int id = instanceID;
            #endif

            if (target is WaveProfile)
            {
                Selection.activeObject = target;
                
                return true;
            }
            
            if (target is Texture2D)
            {
                var path = AssetDatabase.GetAssetPath(id);
                Object asset = AssetDatabase.LoadMainAssetAtPath(path);

                if (asset is WaveProfile)
                {
                    Selection.activeObject = target;
                
                    return true;
                }
            }

            return false; 
        }
        
        [MenuItem("Assets/Create/Water/波浪配置")]
        private static void CreateAsset()
        {
            WaveProfile asset = ScriptableObject.CreateInstance<WaveProfile>();
            ProjectWindowUtil.CreateAsset(asset, "New Wave Profile.asset");

            asset.UpdateShaderParameters();
        }

        public static WaveProfile LoadFromLUT(Texture lut)
        {
            if (lut == null) return null;
            
            string assetPath = AssetDatabase.GetAssetPath(lut);
                
            //Debug.Log($"Wave profile loaded: {assetPath}");
            
            return (WaveProfile)AssetDatabase.LoadMainAssetAtPath(assetPath);
        }

        public static WaveProfile LoadFromMaterial(Material material)
        {
            Texture lut = material.GetTexture("_WaveProfile");

            return LoadFromLUT(lut);
        }
        
        public static WaveProfile LoadFromWaterObject(WaterObject waterObject)
        {
            return LoadFromMaterial(waterObject.material);
        }

        public override bool HasPreviewGUI()
        {
            return false;
        }
        
        public static WaveProfile GetDefault()
        {
            string assetPath = AssetDatabase.GUIDToAssetPath("1ca4610f5bf9e2f4bb39535503a79eeb");
            
            return (WaveProfile)AssetDatabase.LoadMainAssetAtPath(assetPath);
        }
        
        class WizardWindow : EditorWindow
        {
            public WaveProfile target;
            private SerializedObject serializedObject;
            private SerializedProperty proceduralSettings;
            
            private void Initialize()
            {
                initialized = true;
                
                if(!target) Debug.LogError("Created null");
                
                serializedObject = new SerializedObject(target);
                proceduralSettings = serializedObject.FindProperty("proceduralSettings");
            }

            [NonSerialized]
            private bool initialized;
            
            private void OnGUI()
            {
                if (!initialized) Initialize();
                
                EditorGUILayout.ObjectField("正在编辑： ", target, typeof(WaveProfile), false);

                if (!target) return;
                
                EditorGUILayout.LabelField("程序化参数", EditorStyles.boldLabel);
                
                serializedObject.Update();
                EditorGUI.BeginChangeCheck();

                UI.ChineseNestedPropertyField(proceduralSettings);
                
                if (EditorGUI.EndChangeCheck())
                {
                    serializedObject.ApplyModifiedProperties();
                    
                    Apply(target.proceduralSettings);
                }
                
                /*
                if (target.shaderParametersLUT)
                {                
                    EditorGUILayout.Space();

                    EditorGUILayout.LabelField("输出查找表（可视化）", EditorStyles.boldLabel);
                    Rect r = EditorGUILayout.GetControlRect();
                    //r.width = 8 * 4;
                    r.height = 37;
                    EditorGUI.DrawPreviewTexture(r, target.shaderParametersLUT);
                }
                */
            }

            private void Apply(WaveProfile.ProceduralSettings settings)
            {
                Undo.RecordObject(target, "随机生成波浪配置");

                settings.Apply((WaveProfile)target);
                
                    
                EditorUtility.SetDirty(target);
            }
        }
    }
}