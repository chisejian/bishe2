using System.Collections.Generic;
using DistantLands.Cozy.Data;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DistantLands.Cozy.EditorScripts
{
    public static class CozySkyGradientGUI
    {
        static readonly string[] RampFields = { "skyRampNight", "skyRampDawn", "skyRampDay", "skyRampDusk" };
        static readonly List<string> PeriodNames = new List<string> { "深夜（Night）", "清晨（Dawn）", "白天（Day）", "傍晚（Dusk）" };
        static readonly List<string> PresetNames = new List<string> { "选择配色…", "自然清透", "橙粉晚霞", "粉蓝天空", "蓝紫暮色" };

        public static void Add(VisualElement parent, SerializedObject serialized)
        {
            AtmosphereProfile profile = serialized.targetObject as AtmosphereProfile;
            if (!profile) return;
            Label title = new Label("天空渐变条（Sky Gradient）");
            title.AddToClassList("h2");
            parent.Add(title);

            Toggle enabled = new Toggle("使用多色天空");
            enabled.BindProperty(serialized.FindProperty("useSkyColorRamp"));
            parent.Add(enabled);

            PopupField<string> presets = new PopupField<string>("配色预设", PresetNames, 0);
            presets.AddToClassList("unity-base-field__aligned");
            parent.Add(presets);

            float time = CozyWeather.instance ? CozyWeather.instance.dayPercentage : 0.5f;
            int period = Mathf.RoundToInt(Mathf.Repeat(time, 1f) * 4f) % 4;
            PopupField<string> periods = new PopupField<string>("编辑时段", PeriodNames, period);
            periods.AddToClassList("unity-base-field__aligned");
            parent.Add(periods);

            GradientField gradient = new GradientField("天空颜色");
            gradient.hdr = true;
            gradient.tooltip = "左端是地平线，右端是天顶。点击色标改色，拖动色标调整颜色分布；建议使用 3～5 个色标。四个时段之间会自动平滑过渡。";
            gradient.AddToClassList("unity-base-field__aligned");
            parent.Add(gradient);
            System.Action bindGradient = () =>
            {
                gradient.Unbind();
                gradient.BindProperty(serialized.FindProperty(RampFields[periods.index]));
            };
            bindGradient();
            periods.RegisterValueChangedCallback(evt => bindGradient());

            presets.RegisterValueChangedCallback(evt =>
            {
                int index = presets.index - 1;
                if (index < 0) return;
                AtmosphereProfile editable = profile;
                string assetPath = AssetDatabase.GetAssetPath(profile);
                if (assetPath.StartsWith("Packages/", System.StringComparison.Ordinal))
                {
                    const string folder = "Assets/Art_游戏美术/COZY_CustomSky";
                    if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "COZY_CustomSky");
                    string newPath = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + PresetNames[index + 1] + ".asset");
                    editable = Object.Instantiate(profile);
                    editable.name = PresetNames[index + 1];
                    AssetDatabase.CreateAsset(editable, newPath);
                    Undo.RegisterCreatedObjectUndo(editable, "创建天空配色副本");
                    CozyWeather sphere = CozyWeather.instance;
                    CozyAtmosphereModule module = sphere ? sphere.GetModule<CozyAtmosphereModule>() : null;
                    if (module && module.atmosphereProfile == profile)
                    {
                        Undo.RecordObject(module, "切换天空配色");
                        module.atmosphereProfile = editable;
                        EditorUtility.SetDirty(module);
                        if (PrefabUtility.IsPartOfPrefabInstance(module))
                            PrefabUtility.RecordPrefabInstancePropertyModifications(module);
                    }
                    Selection.activeObject = editable;
                }
                Undo.RecordObject(editable, "应用天空配色");
                Gradient[] ramps = CozySkyGradientPresets.Create(index);
                editable.skyRampNight = ramps[0];
                editable.skyRampDawn = ramps[1];
                editable.skyRampDay = ramps[2];
                editable.skyRampDusk = ramps[3];
                editable.useSkyColorRamp = true;
                editable.MarkSkyRampDirty();
                EditorUtility.SetDirty(editable);
                AssetDatabase.SaveAssets();
                if (editable == profile)
                {
                    serialized.Update();
                    bindGradient();
                }
                SceneView.RepaintAll();
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            });

            gradient.RegisterValueChangedCallback(evt =>
            {
                profile.MarkSkyRampDirty();
                SceneView.RepaintAll();
            });

            Label direction = new Label("地平线 ← 渐变条 → 天顶");
            direction.style.marginBottom = 10;
            parent.Add(direction);
        }
    }
}
