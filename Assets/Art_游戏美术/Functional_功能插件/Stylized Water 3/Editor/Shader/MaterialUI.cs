// Stylized Water 3 by Staggart Creations (http://staggart.xyz)
// COPYRIGHT PROTECTED UNDER THE UNITY ASSET STORE EULA (https://unity.com/legal/as-terms)
//    • Copying or referencing source code for the production of new asset store, or public, content is strictly prohibited!
//    • Uploading this file to a public repository will subject it to an automated DMCA takedown request.


//#define DEFAULT_GUI

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEditor.AnimatedValues;
#if URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace StylizedWater3
{
    public partial class MaterialUI : ShaderGUI
    {
#if URP
        private MaterialEditor materialEditor;
        
        private MaterialProperty _ZWrite;
        private MaterialProperty _ZClip;
        private MaterialProperty _Cull;
        private MaterialProperty _DepthOffset;
        private MaterialProperty _ShadingMode;
        private MaterialProperty _Direction;
        private MaterialProperty _Speed;
        
        private MaterialProperty _RiverModeLegacy;
        private MaterialProperty _SlopeStretching;
        private MaterialProperty _SlopeSpeed;
        private MaterialProperty _SlopeAngleThreshold;
        private MaterialProperty _SlopeAngleFalloff;
        private MaterialProperty _SlopeFoam;

        private MaterialProperty _BaseColor;
        private MaterialProperty _ShallowColor;
        private MaterialProperty _ColorAbsorption;
        
        private MaterialProperty _HorizonColor;
        private MaterialProperty _HorizonDistance;
        private MaterialProperty _DepthVertical;
        private MaterialProperty _DepthHorizontal;
        private MaterialProperty _VertexColorTransparency;
        private MaterialProperty _FogSource;
        
        private MaterialProperty _WaveTint;
        private MaterialProperty _WorldSpaceUV;
        private MaterialProperty _TranslucencyStrength;
        private MaterialProperty _TranslucencyStrengthDirect;
        private MaterialProperty _TranslucencyExp;
        private MaterialProperty _TranslucencyCurvatureMask;
        private MaterialProperty _EdgeFade;
        private MaterialProperty _ShadowStrength;

        private MaterialProperty _CausticsTex;
        private MaterialProperty _CausticsBrightness;
        private MaterialProperty _CausticsChromance;
        private MaterialProperty _CausticsTiling;
        private MaterialProperty _CausticsSpeed;
        private MaterialProperty _CausticsDistortion;
        private MaterialProperty _EnableDirectionalCaustics;
        private MaterialProperty _RefractionStrength;
        private MaterialProperty _RefractionChromaticAberration;

        private MaterialProperty _UnderwaterSurfaceSmoothness;
        private MaterialProperty _UnderwaterRefractionOffset;
        private MaterialProperty _UnderwaterReflectionStrength;

        private MaterialProperty _IntersectionFoamOn;
        private MaterialProperty _IntersectionSource;
        private MaterialProperty _IntersectionSharp;
        private MaterialProperty _IntersectionNoise;
        private MaterialProperty _IntersectionColor;
        private MaterialProperty _IntersectionLength;
        private MaterialProperty _IntersectionClipping;
        private MaterialProperty _IntersectionFalloff;
        private MaterialProperty _IntersectionTiling;
        private MaterialProperty _IntersectionDistortion;
        private MaterialProperty _IntersectionRippleDist;
        private MaterialProperty _IntersectionRippleStrength;
        private MaterialProperty _IntersectionRippleSpeed;
        private MaterialProperty _IntersectionSpeed;

        private MaterialProperty _FoamTex;
        private MaterialProperty _SlopeFoamTex;
        private MaterialProperty _FoamColor;
        private MaterialProperty _FoamSpeed;
        private MaterialProperty _FoamSubSpeed;
        private MaterialProperty _FoamTiling;
        private MaterialProperty _FoamSubTiling;
        private MaterialProperty _FoamDistortion;
        private MaterialProperty _FoamCrestMinMaxHeight;
        private MaterialProperty _DistanceFoamFadeDist;
        private MaterialProperty _DistanceFoamTiling;
        
        private MaterialProperty _FoamBubblesSpread;
        private MaterialProperty _FoamBubblesStrength;
        private MaterialProperty _FoamBaseAmount;
        private MaterialProperty _FoamStrength;
        private MaterialProperty _FoamClipping;
        private MaterialProperty _VertexColorFoam;

        private MaterialProperty _FoamTexDynamic;
        private MaterialProperty _FoamSpeedDynamic;
        private MaterialProperty _FoamSubSpeedDynamic;
        private MaterialProperty _FoamTilingDynamic;
        private MaterialProperty _FoamSubTilingDynamic;
        private MaterialProperty _FoamClippingDynamic;

        private MaterialProperty _BumpMap;
        private MaterialProperty _BumpMapSlope;
        private MaterialProperty _BumpMapLarge;
        private MaterialProperty _NormalTiling;
        private MaterialProperty _NormalSubTiling;
        private MaterialProperty _NormalStrength;
        private MaterialProperty _NormalSpeed;
        private MaterialProperty _NormalSubSpeed;
        private MaterialProperty _DistanceNormalsFadeDist;
        private MaterialProperty _DistanceNormalsTiling;
        private MaterialProperty _SparkleIntensity;
        private MaterialProperty _SparkleSize;

        private MaterialProperty _SunReflectionSize;
        private MaterialProperty _SunReflectionStrength;
        private MaterialProperty _SunReflectionDistortion;
        private MaterialProperty _SunReflectionSharp;
        
        private MaterialProperty _PointSpotLightReflectionStrength;
        private MaterialProperty _PointSpotLightReflectionSize;
        private MaterialProperty _PointSpotLightReflectionDistortion;
        private MaterialProperty _PointSpotLightReflectionSharp;
        
        private MaterialProperty _ReflectionStrength;
        private MaterialProperty _ReflectionDistortion;
        private MaterialProperty _ReflectionBlur;
        private MaterialProperty _ReflectionFresnel;
        private MaterialProperty _ReflectionLighting;
        private MaterialProperty _ScreenSpaceReflectionsEnabled;

        private MaterialProperty _WaveProfile;
        private MaterialProperty _WaveSpeed;
        private MaterialProperty _WaveFrequency;
        private MaterialProperty _WaveHeight;
        private MaterialProperty _VertexColorWaveFlattening;
        private MaterialProperty _WaveNormalStr;
        private MaterialProperty _WaveFadeDistance;
        private MaterialProperty _WaveSteepness;
        private MaterialProperty _WaveMaxLayers;
        
        private MaterialProperty _TessValue;
        private MaterialProperty _TessMin;
        private MaterialProperty _TessMax;

        private bool tesselationEnabled;

        private UI.Material.Section generalSection;
        private UI.Material.Section renderingSection;
        private UI.Material.Section lightingSection;
        private UI.Material.Section colorSection;
        private UI.Material.Section underwaterSection;
        private UI.Material.Section normalsSection;
        private UI.Material.Section lightReflectionSection;
        private UI.Material.Section environmentReflectionSection;
        private UI.Material.Section intersectionSection;
        private UI.Material.Section foamSection;
        private UI.Material.Section wavesSection;
        private List<UI.Material.Section> sections;

        //Keyword states
        private MaterialProperty _LightingOn;
        private MaterialProperty _ReceiveShadows;
        private MaterialProperty _FlatShadingOn;
        private MaterialProperty _TranslucencyOn;
        private MaterialProperty _RiverModeOn;
        private MaterialProperty _SpecularReflectionsOn;
        private MaterialProperty _EnvironmentReflectionsOn;
        private MaterialProperty _DisableDepthTexture;
        private MaterialProperty _CausticsOn;
        private MaterialProperty _NormalMapOn;
        private MaterialProperty _DistanceNormalsOn;
        private MaterialProperty _FoamOn;
        private MaterialProperty _FoamDistanceOn;
        private MaterialProperty _RefractionOn;
        private MaterialProperty _WavesOn;
        
        private MaterialProperty _ReceiveDynamicEffectsHeight;
        private MaterialProperty _ReceiveDynamicEffectsFoam;
        private MaterialProperty _ReceiveDynamicEffectsNormal;

        private MaterialProperty _CurvedWorldBendSettings;
        
        private GUIContent simpleShadingContent;
        private GUIContent advancedShadingContent;

        private bool initialized;
        private bool transparentShadowsEnabled;
        private bool depthAfterTransparents = false;
        private bool underwaterRenderingInstalled;
        private bool dynamicEffectsInstalled;
        private bool riverModelerInstalled;
        
        private List<Texture2D> foamTextures;
        private List<Texture2D> normalMapTextures;
        private List<Texture2D> causticsTextures;

        private StylizedWaterRenderFeature renderFeature;
        [NonSerialized]
        private WaveProfile waveProfile;

        private WaterShaderImporter importer;
        private bool requiresRecompile;
        private string recompileMessage;
        
        private void FindProperties(MaterialProperty[] props, Material material)
        {
            tesselationEnabled = material.HasProperty("_TessValue");

            if (tesselationEnabled)
            {
                _TessValue = FindProperty("_TessValue", props);
                _TessMin = FindProperty("_TessMin", props);
                _TessMax = FindProperty("_TessMax", props);
            }

            _Cull = FindProperty("_Cull", props);
            _ZWrite = FindProperty("_ZWrite", props);
            _ZClip = FindProperty("_ZClip", props);
            _DepthOffset = FindProperty("_DepthOffset", props);
            _ShadingMode = FindProperty("_ShadingMode", props);
            _ShadowStrength = FindProperty("_ShadowStrength", props);
            _Direction = FindProperty("_Direction", props);
            _Speed = FindProperty("_Speed", props);

            _RiverModeLegacy = FindProperty("_RiverModeLegacy", props);
            _SlopeStretching = FindProperty("_SlopeStretching", props);
            _SlopeSpeed = FindProperty("_SlopeSpeed", props);
            _SlopeAngleThreshold = FindProperty("_SlopeAngleThreshold", props);
            _SlopeAngleFalloff = FindProperty("_SlopeAngleFalloff", props);
            _SlopeFoam = FindProperty("_SlopeFoam", props);
            
            _DisableDepthTexture = FindProperty("_DisableDepthTexture", props);
            _RefractionOn = FindProperty("_RefractionOn", props);

            _BaseColor = FindProperty("_BaseColor", props);
            _ShallowColor = FindProperty("_ShallowColor", props);
            _ColorAbsorption = FindProperty("_ColorAbsorption", props);
            //_Smoothness = FindProperty("_Smoothness", props);
            //_Metallic = FindProperty("_Metallic", props);
            _HorizonColor = FindProperty("_HorizonColor", props);
            _HorizonDistance = FindProperty("_HorizonDistance", props);
            _DepthVertical = FindProperty("_DepthVertical", props);
            _DepthHorizontal = FindProperty("_DepthHorizontal", props);
            _VertexColorTransparency = FindProperty("_VertexColorTransparency", props);
            _FogSource = FindProperty("_FogSource", props);

            _WaveTint = FindProperty("_WaveTint", props);
            _WorldSpaceUV = FindProperty("_WorldSpaceUV", props);
            _TranslucencyStrength = FindProperty("_TranslucencyStrength", props);
            _TranslucencyStrengthDirect = FindProperty("_TranslucencyStrengthDirect", props);
            _TranslucencyExp = FindProperty("_TranslucencyExp", props);
            _TranslucencyCurvatureMask = FindProperty("_TranslucencyCurvatureMask", props);
            _EdgeFade = FindProperty("_EdgeFade", props);

            _CausticsOn = FindProperty("_CausticsOn", props);
            _CausticsTex = FindProperty("_CausticsTex", props);
            _CausticsBrightness = FindProperty("_CausticsBrightness", props);
            _CausticsChromance = FindProperty("_CausticsChromance", props);
            _CausticsTiling = FindProperty("_CausticsTiling", props);
            _CausticsSpeed = FindProperty("_CausticsSpeed", props);
            _CausticsDistortion = FindProperty("_CausticsDistortion", props);
            _EnableDirectionalCaustics = FindProperty("_EnableDirectionalCaustics", props);
            _RefractionStrength = FindProperty("_RefractionStrength", props);
            _RefractionChromaticAberration = FindProperty("_RefractionChromaticAberration", props);
            
            _UnderwaterSurfaceSmoothness = FindProperty("_UnderwaterSurfaceSmoothness", props);
            _UnderwaterRefractionOffset = FindProperty("_UnderwaterRefractionOffset", props);
            _UnderwaterReflectionStrength = FindProperty("_UnderwaterReflectionStrength", props);
            
            _IntersectionSource = FindProperty("_IntersectionSource", props);
            _IntersectionSharp = FindProperty("_IntersectionSharp", props);

            _IntersectionNoise = FindProperty("_IntersectionNoise", props);
            _IntersectionColor = FindProperty("_IntersectionColor", props);
            _IntersectionLength = FindProperty("_IntersectionLength", props);
            _IntersectionClipping = FindProperty("_IntersectionClipping", props);
            _IntersectionFalloff = FindProperty("_IntersectionFalloff", props);
            _IntersectionTiling = FindProperty("_IntersectionTiling", props);
            _IntersectionDistortion = FindProperty("_IntersectionDistortion", props);
            _IntersectionRippleDist = FindProperty("_IntersectionRippleDist", props);
            _IntersectionRippleStrength = FindProperty("_IntersectionRippleStrength", props);
            _IntersectionRippleSpeed = FindProperty("_IntersectionRippleSpeed", props);
            _IntersectionSpeed = FindProperty("_IntersectionSpeed", props);
            
            _FoamTex = FindProperty("_FoamTex", props);
            _SlopeFoamTex = FindProperty("_SlopeFoamTex", props);
            _FoamColor = FindProperty("_FoamColor", props);
            _FoamSpeed = FindProperty("_FoamSpeed", props);
            _FoamSubSpeed = FindProperty("_FoamSubSpeed", props);
            _FoamTiling = FindProperty("_FoamTiling", props);
            _FoamSubTiling = FindProperty("_FoamSubTiling", props);
            _FoamDistortion = FindProperty("_FoamDistortion", props);
            _FoamBaseAmount = FindProperty("_FoamBaseAmount", props);
            _FoamStrength = FindProperty("_FoamStrength", props);
            _FoamClipping = FindProperty("_FoamClipping", props);
            _FoamCrestMinMaxHeight = FindProperty("_FoamCrestMinMaxHeight", props);
            _DistanceFoamFadeDist = FindProperty("_DistanceFoamFadeDist", props);
            _DistanceFoamTiling = FindProperty("_DistanceFoamTiling", props);
            
            _FoamBubblesSpread = FindProperty("_FoamBubblesSpread", props);
            _FoamBubblesStrength = FindProperty("_FoamBubblesStrength", props);
            _VertexColorFoam = FindProperty("_VertexColorFoam", props);
            
            _FoamTexDynamic = FindProperty("_FoamTexDynamic", props);
            _FoamSpeedDynamic = FindProperty("_FoamSpeedDynamic", props);
            _FoamSubSpeedDynamic = FindProperty("_FoamSubSpeedDynamic", props);
            _FoamTilingDynamic = FindProperty("_FoamTilingDynamic", props);
            _FoamSubTilingDynamic = FindProperty("_FoamSubTilingDynamic", props);
            _FoamClippingDynamic = FindProperty("_FoamClippingDynamic", props);

            _BumpMap = FindProperty("_BumpMap", props);
            _BumpMapSlope = FindProperty("_BumpMapSlope", props);
            _NormalTiling = FindProperty("_NormalTiling", props);
            _NormalSubTiling = FindProperty("_NormalSubTiling", props);
            _NormalStrength = FindProperty("_NormalStrength", props);
            _NormalSpeed = FindProperty("_NormalSpeed", props);
            _NormalSubSpeed = FindProperty("_NormalSubSpeed", props);

            _BumpMapLarge = FindProperty("_BumpMapLarge", props);
            _DistanceNormalsFadeDist = FindProperty("_DistanceNormalsFadeDist", props);
            _DistanceNormalsTiling = FindProperty("_DistanceNormalsTiling", props);
            
            _SparkleIntensity = FindProperty("_SparkleIntensity", props);
            _SparkleSize = FindProperty("_SparkleSize", props);

            _SunReflectionSize = FindProperty("_SunReflectionSize", props);
            _SunReflectionStrength = FindProperty("_SunReflectionStrength", props);
            _SunReflectionDistortion = FindProperty("_SunReflectionDistortion", props);
            _SunReflectionSharp = FindProperty("_SunReflectionSharp", props);
            
            _PointSpotLightReflectionStrength = FindProperty("_PointSpotLightReflectionStrength", props);
            _PointSpotLightReflectionSize = FindProperty("_PointSpotLightReflectionSize", props);
            _PointSpotLightReflectionDistortion = FindProperty("_PointSpotLightReflectionDistortion", props);
            _PointSpotLightReflectionSharp = FindProperty("_PointSpotLightReflectionSharp", props);
            
            _ReflectionStrength = FindProperty("_ReflectionStrength", props);
            _ReflectionDistortion = FindProperty("_ReflectionDistortion", props);
            _ReflectionBlur = FindProperty("_ReflectionBlur", props);
            _ReflectionFresnel = FindProperty("_ReflectionFresnel", props);
            _ReflectionLighting = FindProperty("_ReflectionLighting", props);
            _ScreenSpaceReflectionsEnabled = FindProperty("_ScreenSpaceReflectionsEnabled", props);
            
            _WaveProfile = FindProperty("_WaveProfile", props);
            _WaveSpeed = FindProperty("_WaveSpeed", props);
            _WaveHeight = FindProperty("_WaveHeight", props);
            _WaveFrequency = FindProperty("_WaveFrequency", props);
            _VertexColorWaveFlattening = FindProperty("_VertexColorWaveFlattening", props);
            _WaveNormalStr = FindProperty("_WaveNormalStr", props);
            _WaveFadeDistance = FindProperty("_WaveFadeDistance", props);
            _WaveSteepness = FindProperty("_WaveSteepness", props);
            _WaveMaxLayers = FindProperty("_WaveMaxLayers", props);

            //Keyword states
            _LightingOn = FindProperty("_LightingOn", props);
            _ReceiveShadows = FindProperty("_ReceiveShadows", props);
            _FlatShadingOn = FindProperty("_FlatShadingOn", props);
            _TranslucencyOn = FindProperty("_TranslucencyOn", props);
            _RiverModeOn = FindProperty("_RiverModeOn", props);
            _FoamOn = FindProperty("_FoamOn", props);
            _FoamDistanceOn = FindProperty("_FoamDistanceOn", props);
            _SpecularReflectionsOn = FindProperty("_SpecularReflectionsOn", props);
            _EnvironmentReflectionsOn = FindProperty("_EnvironmentReflectionsOn", props);
            _IntersectionFoamOn = FindProperty("_IntersectionFoamOn", props);
            _NormalMapOn = FindProperty("_NormalMapOn", props);
            _DistanceNormalsOn = FindProperty("_DistanceNormalsOn", props);
            _WavesOn = FindProperty("_WavesOn", props);
            
            _ReceiveDynamicEffectsHeight = FindProperty("_ReceiveDynamicEffectsHeight", props);
            _ReceiveDynamicEffectsFoam = FindProperty("_ReceiveDynamicEffectsFoam", props);
            _ReceiveDynamicEffectsNormal = FindProperty("_ReceiveDynamicEffectsNormal", props);

            if(material.HasProperty("_CurvedWorldBendSettings")) _CurvedWorldBendSettings = FindProperty("_CurvedWorldBendSettings", props);
            
            simpleShadingContent = new GUIContent("简单模式", 
             "适合移动设备。");

            advancedShadingContent = new GUIContent("高级模式",
                "高级模式包括：\n\n" +
                "• 基于物理的折射与色散\n" +
                "• 点光源及聚光灯焦散与透光散射\n" +
                "• 水下阴影中的焦散遮罩" +
                "• 双重采样水体深度/雾效，获得更准确的折射\n" +
                "• 更准确的灯光颜色与透光散射混合\n" +
                "• 额外采样远距法线纹理");

            if (_WaveProfile.textureValue && !waveProfile)
            {
                waveProfile = WaveProfileEditor.LoadFromLUT(_WaveProfile.textureValue);
            }
        }

        private ShaderMessage[] shaderMessages;
        private void OnEnable(MaterialEditor materialEditorIn)
        {
            sections = new List<UI.Material.Section>();
            sections.Add(generalSection = new UI.Material.Section(materialEditorIn,"GENERAL", new GUIContent("常规", UI.Icons.General)));
            sections.Add(renderingSection = new UI.Material.Section(materialEditorIn,"RENDERING", new GUIContent("渲染", UI.Icons.Rendering)));
            sections.Add(lightingSection = new UI.Material.Section(materialEditorIn,"LIGHTING", new GUIContent("光照", UI.Icons.Lighting)));
            sections.Add(colorSection = new UI.Material.Section(materialEditorIn,"COLOR", new GUIContent("颜色", UI.Icons.Color, "控制水体基础颜色与透明度。")));
            sections.Add(normalsSection = new UI.Material.Section(materialEditorIn,"NORMALS", new GUIContent("法线", UI.Icons.Normals,"法线贴图表示水面的细微起伏，用于光照与反射。")));
            sections.Add(underwaterSection = new UI.Material.Section(materialEditorIn,"UNDERWATER", new GUIContent("水下效果", UI.Icons.Underwater,"控制从水面上方看到的水下外观，并不等同于进入水下的渲染。")));
            sections.Add(lightReflectionSection = new UI.Material.Section(materialEditorIn,"LIGHT_REFLECTIONS", new GUIContent("灯光反射", UI.Icons.LightReflections, "方向光、点光源和聚光灯产生的实时镜面高光。 ")));
            sections.Add(environmentReflectionSection = new UI.Material.Section(materialEditorIn,"ENVIRONMENT_REFLECTIONS", new GUIContent("环境反射", UI.Icons.EnvironmentReflections, "来自反射探针、平面反射和屏幕空间反射的环境倒影。")));
            sections.Add(foamSection = new UI.Material.Section(materialEditorIn,"FOAM", new GUIContent("水面泡沫", UI.Icons.SurfaceFoam)));
            sections.Add(intersectionSection = new UI.Material.Section(materialEditorIn,"INTERSECTION", new GUIContent("交界泡沫", UI.Icons.IntersectionFoam,"在接触水面的不透明物体周围绘制泡沫。")));
            sections.Add(wavesSection = new UI.Material.Section(materialEditorIn,"WAVES", new GUIContent("波浪", UI.Icons.Waves, "参数化 Gerstner 波，改变水面曲率并使网格顶点产生动画。")));
            
            underwaterRenderingInstalled = StylizedWaterEditor.UnderwaterRenderingInstalled();
            dynamicEffectsInstalled = StylizedWaterEditor.DynamicEffectsInstalled();
            riverModelerInstalled = StylizedWaterEditor.RiverModelerInstalled();

            #if URP
            transparentShadowsEnabled = PipelineUtilities.TransparentShadowsEnabled();
            depthAfterTransparents = PipelineUtilities.IsDepthAfterTransparents();
            #endif

            Material mat = (Material)materialEditorIn.target;

            foreach (UnityEngine.Object target in materialEditorIn.targets)
            {
                MaterialChanged((Material)target);
            }

            shaderMessages = ShaderConfigurator.GetErrorMessages(mat.shader);

            importer = WaterShaderImporter.GetForShader(mat.shader);
            requiresRecompile = importer.RequiresRecompilation(out recompileMessage);
            
            string rootFolder = AssetInfo.GetRootFolder();
            LoadTextures(rootFolder + "Materials/Textures/Foam", ref foamTextures);
            //Default white texture
            foamTextures.Add(Texture2D.whiteTexture);
            LoadTextures(rootFolder + "Materials/Textures/Normals", ref normalMapTextures);
            //Default flat normal
            normalMapTextures.Add(Texture2D.normalTexture);
            LoadTextures(rootFolder + "Materials/Textures/Caustics", ref causticsTextures);
            
            renderFeature = StylizedWaterRenderFeature.GetDefault();

            initialized = true;
        }

        private void LoadTextures(string folderPath, ref List<Texture2D> collection)
        {
            string[] contentGUIDS = AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath });

            collection = new List<Texture2D>();
            
            foreach (var guid in contentGUIDS)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                
                collection.Add(tex);
            }
        }
        
        public override void OnClosed(Material material)
        {
            initialized = false;
        }

        partial void DrawDynamicEffectsUI();

        //https://github.com/Unity-Technologies/Graphics/blob/648184ec8405115e2fcf4ad3023d8b16a191c4c7/com.unity.render-pipelines.universal/Editor/ShaderGUI/BaseShaderGUI.cs
        public override void OnGUI(MaterialEditor materialEditorIn, MaterialProperty[] props)
        {
            this.materialEditor = materialEditorIn;

            materialEditor.SetDefaultGUIWidths();
            materialEditor.UseDefaultMargins();
            EditorGUIUtility.labelWidth = 0f;

            Material material = materialEditor.target as Material;

            //Requires refetching for undo/redo to function
            FindProperties(props, material);

#if DEFAULT_GUI
            base.OnGUI(materialEditor, props);
            return;
#endif
            
            if (!initialized)
            {
                OnEnable(materialEditor);
            }
            
            ShaderPropertiesGUI(material);
            
            UI.DrawFooter();
        }

        public void ShaderPropertiesGUI(Material material)
        {
            DrawHeader();
            
            DrawDynamicEffectsUI();
            
            EditorGUILayout.Space();
            
            EditorGUI.BeginChangeCheck();
            
            DrawGeneral();
            DrawRendering(material);
            DrawLighting();
            DrawColor();
            DrawNormals();
            DrawUnderwater();
            DrawFoam();
            DrawIntersection();
            DrawLightReflections();
            DrawEnvironmentReflections();
            DrawWaves();

            EditorGUILayout.Space();

            if (material.HasProperty("_CurvedWorldBendSettings"))
            {
                EditorGUILayout.Space();

                EditorGUILayout.LabelField("Curved World 2020", EditorStyles.boldLabel);
                DrawShaderProperty(_CurvedWorldBendSettings, UI.ChineseLabel(_CurvedWorldBendSettings.displayName));
                EditorGUILayout.Space();
            }
            
            if (EditorGUI.EndChangeCheck())
            {
                foreach (var obj in  materialEditor.targets)
                    MaterialChanged((Material)obj);
            }
        }

        public override void OnMaterialInteractivePreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background)
        {
            //base.OnMaterialInteractivePreviewGUI(materialEditor, r, background);
        }

        //Material sphere preview is mostly useless, due to simplistic rendering. Overlay an icon instead
        public override void OnMaterialPreviewGUI(MaterialEditor materialEditor, Rect rect, GUIStyle background)
        {
            GUI.DrawTexture(rect, UI.AssetIcon, ScaleMode.ScaleToFit);
        }

        void DrawNotifications()
        {
            UI.DrawNotification(!UniversalRenderPipeline.asset, "当前未启用通用渲染管线（URP）！", "查看设置", StylizedWaterEditor.OpenGraphicsSettings, MessageType.Error);

            if (!UniversalRenderPipeline.asset) return;
            
            if (UniversalRenderPipeline.asset && initialized)
            {
                UI.DrawNotification(
                    UniversalRenderPipeline.asset.supportsCameraDepthTexture == false &&
                    _DisableDepthTexture.floatValue == 0f,
                    "当前材质配置需要深度纹理，但该功能已禁用。",
                    "启用",
                    StylizedWaterEditor.EnableDepthTexture,
                    MessageType.Error);
                
                UI.DrawNotification(
                    UniversalRenderPipeline.asset.supportsCameraOpaqueTexture == false && (_RefractionOn.floatValue == 1f || _ScreenSpaceReflectionsEnabled.floatValue > 0),
                    "当前材质配置需要不透明纹理，但该功能已禁用。",
                    "启用",
                    StylizedWaterEditor.EnableOpaqueTexture,
                    MessageType.Error);
            }
            
            #if UNITY_6000_0_OR_NEWER
            if (tesselationEnabled && UniversalRenderPipeline.asset.gpuResidentDrawerMode != GPUResidentDrawerMode.Disabled)
            {
                UI.DrawNotification(true, "【Unity 6+】不支持同时使用 GPU Resident Drawer 与曲面细分！" +
                                          "\n\nEither disable Tessellation (under the Rendering tab), or disable GPU Resident Drawer in your pipeline settings.", MessageType.Error);
            }
            #endif
            
            #if URP
            UI.DrawNotification(PipelineUtilities.RenderGraphEnabled() == false, "项目中禁用了 Render Graph（渲染图），部分渲染功能不可用。", "启用", () =>
            {
                PipelineUtilities.SetRenderGraphCompatibilityMode(false);
            }, MessageType.Error);
            #endif
            
            UI.DrawNotification(depthAfterTransparents && _DisableDepthTexture.floatValue < 0.5, "\n默认渲染器的深度纹理模式设为“透明物体之后”。\n\n水体材质可能无法正确渲染。\n", MessageType.Warning);
            
            if (shaderMessages != null && shaderMessages.Length > 0)
            {
                Material targetMat = (Material)materialEditor.target;
                UI.DrawNotification(shaderMessages != null, $"着色器存在 {shaderMessages.Length} 处编译错误。\n\n请检查 Inspector（检查器）查看详情。", "查看", () => Selection.activeObject = targetMat.shader, MessageType.Error);
            }
            
            UI.DrawNotification(
                requiresRecompile,
                "\n" +
                "需要重新编译着色器。" +
                "\n" 
                + recompileMessage 
                + "\n",
                "修复",
                () =>
                {
                    importer.Reimport();
                    requiresRecompile = false;
                },
                MessageType.Warning);
        }

        private void DrawRenderFeatureNotification()
        {
            if (!renderFeature)
            {
                UI.DrawNotification(true, "默认渲染器尚未添加 Stylized Water 渲染功能。" +
                                          "\n\nFeatures such as Directional Caustics and Screen-space Reflections are unavailable.", "添加", () =>
                {
                    PipelineUtilities.ValidateRenderFeatureSetup<StylizedWaterRenderFeature>("Stylized Water 3");
                    renderFeature = StylizedWaterRenderFeature.GetDefault();
                }, MessageType.Info);
            }
        }

        private void MaterialChanged(Material material)
        {
            if (material == null) throw new ArgumentNullException(nameof(material));

            SetMaterialKeywords(material);
            
            material.SetTexture("_CausticsTex", _CausticsTex.textureValue);
            material.SetTexture("_BumpMap", _BumpMap.textureValue);
            material.SetTexture("_BumpMapSlope", _BumpMapSlope.textureValue);
            material.SetTexture("_BumpMapLarge", _BumpMapLarge.textureValue);
            material.SetTexture("_FoamTex", _FoamTex.textureValue);
            material.SetTexture("_SlopeFoamTex", _SlopeFoamTex.textureValue);
            material.SetTexture("_IntersectionNoise", _IntersectionNoise.textureValue);

            if(_DisableDepthTexture.floatValue < 0.5 && _ZClip.floatValue < 0.5)
            {
                Debug.LogWarning($"The ZClip option was re-enabled on {material.name}, which is required if the Disable Depth Texture option is off.");
                material.SetFloat("_ZClip", 1);
            }

            if(_WaveFrequency.hasMixedValue == false) _WaveFrequency.floatValue = Mathf.Max(_WaveFrequency.floatValue, 0.1f);
            
            if (dynamicEffectsInstalled)
            {
                material.SetTexture("_FoamTexDynamic", _FoamTexDynamic.textureValue);
            }
            
            UpgradeObsoleteProperties(material);
        }

        private void SetMaterialKeywords(Material material)
        {
#if URP
            //Keywords;
            CoreUtils.SetKeyword(material, "_ADVANCED_SHADING", material.GetFloat("_ShadingMode") == 1f);

            if (material.GetFloat("_FoamOn") > 0.5)
            {
                CoreUtils.SetKeyword(material, "_SURFACE_FOAM_SINGLE", true);
                CoreUtils.SetKeyword(material, "_SURFACE_FOAM_DUAL", material.GetFloat("_FoamDistanceOn") > 0.5);
            }
            else
            {
                CoreUtils.SetKeyword(material, "_SURFACE_FOAM_SINGLE", false);
                CoreUtils.SetKeyword(material, "_SURFACE_FOAM_DUAL", false);
            }
#endif
        }
        
        private void DrawHeader()
        {
            Rect rect = EditorGUILayout.BeginHorizontal();
            
            //Negate room made for parameter locking (material variants functionality)
            rect.xMin -= 15f;
            rect.yMin += 5f;

            GUIContent c = new GUIContent("版本 " + AssetInfo.INSTALLED_VERSION);
            rect.width = EditorStyles.label.CalcSize(c).x;
            //rect.x += (rect.width * 2f);
            rect.y -= 3f;
            GUI.Label(rect, c, EditorStyles.label);

            rect.x += rect.width + 3f;
            rect.y -= 2f;
            rect.width = 16f;
            rect.height = 16f;
            
            GUI.DrawTexture(rect, EditorGUIUtility.IconContent("preAudioLoopOff").image);
            if (Event.current.type == EventType.MouseDown)
            {
                if (rect.Contains(Event.current.mousePosition) && Event.current.button == 0)
                {
                    AssetInfo.VersionChecking.GetLatestVersionPopup();
                    Event.current.Use();
                }
            }

            if (rect.Contains(Event.current.mousePosition))
            {
                Rect tooltipRect = rect;
                tooltipRect.y -= 20f;
                tooltipRect.width = 120f;
                GUI.Label(tooltipRect, "检查更新", GUI.skin.button);
            }
            
            c = new GUIContent(" 打开插件管理中心", EditorGUIUtility.IconContent("_Help").image, "查看帮助及第三方兼容集成");
            
            Rect assetWindowBtnRtc = EditorGUILayout.GetControlRect();
            assetWindowBtnRtc.width = (EditorStyles.miniLabel.CalcSize(c).x + 32f);
            assetWindowBtnRtc.x = EditorGUIUtility.currentViewWidth - assetWindowBtnRtc.width - 17f;
            assetWindowBtnRtc.height = 20f;

            if (GUI.Button(assetWindowBtnRtc, c))
            {
                HelpWindow.ShowWindow();
            }
            
            Rect tooltipBtnRtc = EditorGUILayout.GetControlRect();
            tooltipBtnRtc.width = 130f;
            tooltipBtnRtc.height = assetWindowBtnRtc.height;
            tooltipBtnRtc.x = assetWindowBtnRtc.x - assetWindowBtnRtc.width + 15f;
            
            UI.ExpandTooltips = GUI.Toggle(tooltipBtnRtc, UI.ExpandTooltips, new GUIContent(" 显示/隐藏详细说明", EditorGUIUtility.IconContent(UI.iconPrefix + (UI.ExpandTooltips ? "animationvisibilitytoggleon" : "animationvisibilitytoggleoff")).image), "Button");
            
            EditorGUILayout.EndHorizontal();
            
            GUILayout.Space(3f);
            
            DrawNotifications();

            if (importer.configurationState.fogIntegration != Integrations.FogAssets.UnityFog)
            {
                EditorGUILayout.LabelField($"当前雾效集成：{importer.configurationState.fogIntegration}" + (importer.settings.autoIntegration ? " （自动）" : ""), EditorStyles.miniLabel);
            }
        }
        
        #region Sections
        private void DrawGeneral()
        {
            generalSection.DrawHeader(() => SwitchSection(generalSection));
            
            if (EditorGUILayout.BeginFadeGroup(generalSection.anim.faded))
            {
                EditorGUILayout.Space();
                
                using (new EditorGUI.DisabledGroupScope(_RiverModeOn.floatValue > 0))
                {
                    DrawShaderProperty(_WorldSpaceUV, new GUIContent(UI.ChineseLabel(_WorldSpaceUV.displayName), "选择网格 UV 或世界空间坐标作为纹理平铺基础。"));
                }
                if(_RiverModeOn.floatValue > 0) EditorGUILayout.HelpBox("启用河流模式时，着色器始终使用网格 UV。", MessageType.None);

                EditorGUILayout.Space();

                EditorGUILayout.LabelField("动画", EditorStyles.boldLabel);

                UI.Material.DrawVector2(_Direction, "方向");
                UI.Material.DrawFloatField(_Speed, label:"速度");
                
                UI.DrawNotification(WaterObject.CustomTime > 0, $"着色器动画由脚本自定义时间值驱动（{WaterObject.CustomTime}）。", MessageType.Info);
                
                if (EditorWindow.focusedWindow && EditorWindow.focusedWindow.GetType() == typeof(SceneView))
                {
                    if (SceneView.lastActiveSceneView.sceneViewState.alwaysRefreshEnabled == false)
                    {
                        UI.DrawNotification("场景视图中关闭了 Always Refresh（始终刷新），水面动画可能不连续。", messageType:MessageType.None);
                    }
                }

                EditorGUILayout.Space();

                DrawShaderProperty(_RiverModeOn, new GUIContent("河流模式",
                        "启用后，所有动画沿 UV 纵向流动，并在斜坡拉伸以表现更快的水流。" +
                        "\n\n水面泡沫也会显示在斜坡上，可为斜坡单独设置法线贴图。"));
                
                if (_RiverModeOn.floatValue > 0 || _RiverModeOn.hasMixedValue)
                {
                    DrawShaderProperty(_RiverModeLegacy, new GUIContent("旧版模式", "如果材质未用于 River Modeler 扩展创建的网格，则启用此项。" +
                        "\n\n" +
                        "River Modeler 会将斜坡权重烘焙到网格；若没有该数据，着色器将实时计算。"), 1);
                    
                    if (_RiverModeLegacy.floatValue > 0.5)
                    {
                        UI.DrawNotification(riverModelerInstalled, "已安装 River Modeler；若材质与其配合使用，请禁用旧版模式。", MessageType.Warning);
                        
                        DrawShaderProperty(_SlopeAngleThreshold, new GUIContent(UI.ChineseLabel(_SlopeAngleThreshold.displayName), "判断水面进入河流斜坡着色的角度。"), 1);
                        DrawShaderProperty(_SlopeAngleFalloff, new GUIContent(UI.ChineseLabel(_SlopeAngleFalloff.displayName), "斜坡效果平滑过渡的角度范围。"), 1);

                        EditorGUILayout.Space();
                    }

                    DrawShaderProperty(_SlopeStretching, new GUIContent("斜坡拉伸", null, "控制斜坡纹理拉伸量，表现更快的水流。"), 1);
                    DrawShaderProperty(_SlopeSpeed, new GUIContent("斜坡流速", null, "斜坡上的动画速度将乘以此值。"), 1);
                }

                EditorGUILayout.Space();
            }
            EditorGUILayout.EndFadeGroup();
        }

        private void DrawRendering(Material material)
        {
            renderingSection.DrawHeader(() => SwitchSection(renderingSection));

            if (EditorGUILayout.BeginFadeGroup(renderingSection.anim.faded))
            {
                if (importer.configurationState.renderingIntegration != Integrations.RenderingAssets.None)
                {
                    EditorGUILayout.LabelField($"当前渲染集成：{importer.configurationState.renderingIntegration}" + (importer.settings.autoIntegration ? " （自动）" : ""), EditorStyles.miniLabel);
                }
                
                EditorGUILayout.Space();
                
                using (new EditorGUILayout.HorizontalScope())
                {
                    MaterialEditor.BeginProperty(_ShadingMode);

                    if (_ShadingMode.hasMixedValue)
                    {
                        DrawShaderProperty(_ShadingMode, advancedShadingContent);
                    }
                    else
                    {
                        EditorGUI.BeginChangeCheck();
                        EditorGUI.showMixedValue = _ShadingMode.hasMixedValue;
                        EditorGUILayout.LabelField(UI.ChineseLabel(_ShadingMode.displayName), GUILayout.Width(EditorGUIUtility.labelWidth));

                        float shadingMode = GUILayout.Toolbar((int)_ShadingMode.floatValue, new GUIContent[] { simpleShadingContent, advancedShadingContent, }, GUILayout.MaxWidth((250f)));

                        if (EditorGUI.EndChangeCheck())
                        {
                            _ShadingMode.floatValue = shadingMode;
                        }
                        EditorGUI.showMixedValue = false;
                    }
                    
                    MaterialEditor.EndProperty();
                }

                if (AssetInfo.IsMobilePlatform)
                {
                    EditorGUILayout.Space();
                    if (importer.settings.forceSimpleShadingOnHardware.HasFlag(WaterShaderImporter.WaterShaderSettings.TargetHardware.Mobile) || importer.settings.forceSimpleShadingOnHardware.HasFlag(WaterShaderImporter.WaterShaderSettings.TargetHardware.MobileVR))
                    {
                        UI.DrawNotification("移动平台会强制使用简单着色，可在着色器设置中禁用此覆盖。");
                    }
                    else
                    {
                        UI.DrawNotification((_ShadingMode.floatValue == 1f), "当前着色模式不适合移动设备。", MessageType.Warning);
                    }
                }
                
                EditorGUILayout.Space();

                materialEditor.EnableInstancingField();

                materialEditor.RenderQueueField();
                GUILayout.Space(-3f);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    
                    if (GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent(UI.iconPrefix + "Toolbar Minus")), EditorStyles.miniButtonLeft, GUILayout.MaxWidth(EditorGUIUtility.fieldWidth / 2))) material.renderQueue--;
                    if (GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent(UI.iconPrefix + "Toolbar Plus")), EditorStyles.miniButtonRight, GUILayout.MaxWidth(EditorGUIUtility.fieldWidth / 2))) material.renderQueue++;
                }
                
                if (material.renderQueue <= 2450 || material.renderQueue >= 3500)
                {
                    UI.DrawNotification("材质必须使用透明渲染队列（2450–3500），否则可能出现渲染瑕疵。", MessageType.Error);
                }
                //materialEditor.DoubleSidedGIField();
                
                EditorGUILayout.Space();

                DrawShaderProperty(_Cull, new GUIContent(UI.ChineseLabel(_Cull.displayName), "控制水面网格哪些面不参与渲染（剔除）。"));
                DrawShaderProperty(_ZWrite, new GUIContent("深度写入（ZWrite）", "启用水体自身的深度排序，允许透明几何体相交；较高波浪建议开启。" +
                                                                                                "\n\n禁用后，其他透明材质会根据其渲染队列或优先级绘制在水体前方或后方。"));
                DrawShaderProperty(_DepthOffset, new GUIContent("深度偏移", "用于避免与下方几何体发生深度冲突。" +
                    "\n" +
                    "负值令多边形更靠近摄像机绘制，正值令其更远。"));
                EditorGUILayout.Space();

                DrawShaderProperty(_DisableDepthTexture, new GUIContent("禁用深度纹理", "深度纹理由渲染管线提供，用于测量水面与前后不透明物体的距离和位置。\n\n" +
                                                                                                            "深度纹理用于颜色渐变、交界效果、焦散和折射等。" +
                                                                                                            "\n\n如果目标渲染配置不包含深度预通道，可禁用此项。"));
                if (_DisableDepthTexture.floatValue > 0.5 || _DisableDepthTexture.hasMixedValue)
                {
                    DrawShaderProperty(_ZClip, new GUIContent("视锥裁剪（ZClip）", "启用后裁掉超出摄像机远裁剪面的水面。" +
                        "\n\n禁用有助于创建延伸至地平线的水体。" +
                        "\n\n注意：边缘淡化、交界泡沫仍会考虑摄像机远裁剪面，这是正常现象。"));
                }
                EditorGUILayout.Space();
                
                EditorGUI.BeginChangeCheck();
                var tessellationTooltip = "动态细分网格三角形，使近处网格拓扑更密集。" +
                                          "\n\n这样可以提供更细致的波浪动画。" +
                                          "\n\n仅支持 Shader Model 4.6+ 的 GPU 以及 Mac/iOS Metal 图形 API，失败时自动退回非细分着色器。";
                tesselationEnabled = EditorGUILayout.Toggle(new GUIContent("曲面细分", tessellationTooltip), tesselationEnabled);
                if(UI.ExpandTooltips) EditorGUILayout.HelpBox(tessellationTooltip, MessageType.None);
                
                if (EditorGUI.EndChangeCheck())
                {
                    foreach (UnityEngine.Object target in materialEditor.targets)
                    {
                        Material mat = (Material)target;
                        bool usingTessellation = mat.shader.name.Contains(ShaderParams.ShaderNames.TESSELLATION_NAME_SUFFIX);

                        string newShaderName = mat.shader.name;

                        if (usingTessellation)
                        {
                            newShaderName = mat.shader.name.Replace(ShaderParams.ShaderNames.TESSELLATION_NAME_SUFFIX, string.Empty);
                        }
                        else
                        {
                            newShaderName += ShaderParams.ShaderNames.TESSELLATION_NAME_SUFFIX;
                        }
                        
                        #if SWS_DEV
                        //Debug.Log("Switching to shader: " + newShaderName);
                        #endif
                        
                        Shader newShader = Shader.Find(newShaderName);
                        if(newShader) AssignNewShaderToMaterial(material, material.shader, newShader);
                        #if SWS_DEV
                        else
                        {
                             Debug.Log("Failed to find tessellation shader with name: " + newShaderName);
                        }
                        #endif
                    }
                }
                
                if (tesselationEnabled && _TessValue != null)
                {
                    UI.DrawNotification(_FlatShadingOn.floatValue > 0 || _FlatShadingOn.hasMixedValue, "已启用平面着色，为达到预期效果不建议使用曲面细分。", MessageType.Warning);
                    
                    EditorGUI.indentLevel++;

                    DrawShaderProperty(_TessValue, UI.ChineseLabel(_TessValue.displayName));
                    #if UNITY_PS4 || UNITY_XBOXONE || UNITY_GAMECORE
                    //AMD recommended performance optimization
                    EditorGUILayout.HelpBox("当前目标平台的值内部限制为 15（AMD 专用优化）。", MessageType.None);
                    #endif
                    UI.Material.DrawFloatField(_TessMin);
                    _TessMin.floatValue = Mathf.Clamp(_TessMin.floatValue, 0f, _TessMax.floatValue - 0.01f);
                    UI.Material.DrawFloatField(_TessMax);
                    EditorGUI.indentLevel--;
                    
                    UI.DrawNotification(material.enableInstancing, "GPU 实例化启用时曲面细分无法正常工作。", MessageType.Warning);
                }
                
                EditorGUILayout.Space();

                if (dynamicEffectsInstalled)
                {
                    EditorGUILayout.LabelField("应用动态效果", EditorStyles.boldLabel);

                    if (UI.ExpandTooltips)
                    {
                        EditorGUILayout.HelpBox("此功能需要动态效果扩展。", MessageType.None);
                    }

                    DrawShaderProperty(_ReceiveDynamicEffectsHeight, new GUIContent("高度", "控制此材质是否应用动态效果的位移。"));
                    DrawShaderProperty(_ReceiveDynamicEffectsFoam, new GUIContent("泡沫"));
                    DrawShaderProperty(_ReceiveDynamicEffectsNormal, new GUIContent("法线"));

                    EditorGUILayout.Space();
                }
            }
            EditorGUILayout.EndFadeGroup();
        }

        private void DrawLighting()
        {
            lightingSection.DrawHeader(() => SwitchSection(lightingSection));

            if (EditorGUILayout.BeginFadeGroup(lightingSection.anim.faded))
            {
                EditorGUILayout.Space();
                
                DrawShaderProperty(_LightingOn, new GUIContent("启用光照", "灯光及环境光（纯色、渐变、天空盒）会影响水体材质。若场景为无光照风格或固定光照，可关闭以跳过光照计算。"));
                
                DrawShaderProperty(_FlatShadingOn, new GUIContent("平面/低多边形着色", "启用后按网格面计算法线，产生低多边形切面效果；需有足够的网格顶点。"));
                UI.DrawNotification(_FlatShadingOn.floatValue > 0 && tesselationEnabled, "已启用曲面细分，为达到预期效果不建议使用它。", MessageType.Warning);

                UI.DrawNotification(_FlatShadingOn.floatValue > 0f && _WavesOn.floatValue == 0f, "波浪禁用时，平面着色效果不明显。", MessageType.Warning);

                DrawShaderProperty(_ReceiveShadows, new GUIContent("接收阴影", "允许水体接收其他物体的实时阴影，并使反射和焦散等灯光效果在阴影中减弱。"));
                if ((_ReceiveShadows.floatValue > 0 || _ReceiveShadows.hasMixedValue) && !transparentShadowsEnabled && _ShadingMode.floatValue != 0)
                {
                    #if URP
                    transparentShadowsEnabled = PipelineUtilities.TransparentShadowsEnabled();
                    #endif
                }
                UI.DrawNotification((_ReceiveShadows.floatValue > 0 || _ReceiveShadows.hasMixedValue) && !transparentShadowsEnabled,
                    "默认 Forward 渲染器未启用透明物体阴影。", "查看设置",
                    StylizedWaterEditor.SelectForwardRenderer, MessageType.Warning);
                
                using (new EditorGUI.DisabledScope(_LightingOn.floatValue < 1f || _LightingOn.hasMixedValue))
                {
                    if ((_ReceiveShadows.floatValue > 0 || _ReceiveShadows.hasMixedValue))
                    {
                        DrawShaderProperty(_ShadowStrength, "强度", 1);
                    }
                    
                    DrawShaderProperty(_NormalStrength, new GUIContent("漫反射光照", "控制法线贴图曲率对方向光漫反射的影响程度。"));
                }

                EditorGUILayout.Space();

                using (new EditorGUI.DisabledScope(_NormalMapOn.floatValue == 0f))
                {
                    EditorGUILayout.LabelField("闪烁高光", EditorStyles.boldLabel);
                    DrawShaderProperty(_SparkleIntensity, new GUIContent("强度", "主方向光的颜色和强度会与此值相乘。"));
                    DrawShaderProperty(_SparkleSize, "大小");
                }
                UI.DrawNotification(_NormalMapOn.floatValue == 0f, "闪烁高光需要启用法线贴图功能。", MessageType.None);
                
                EditorGUILayout.Space();

                DrawShaderProperty(_TranslucencyOn, new GUIContent("透光散射", "模拟阳光穿过水面并散射的效果，通常在较低的入射角下较明显。"));

                if (_TranslucencyOn.floatValue > 0 || _TranslucencyOn.hasMixedValue)
                {
                    DrawShaderProperty(_TranslucencyStrength, new GUIContent("强度", "作为灯光强度的倍率。"), 1);
                    DrawShaderProperty(_TranslucencyExp, new GUIContent("指数", "控制效果的宽度和范围。"), 1);
                    DrawShaderProperty(_TranslucencyCurvatureMask, new GUIContent("曲率遮罩", "依据表面方向遮罩效果，背向太阳的表面效果较弱。"), 1);
                    
                    EditorGUILayout.Space();

                    DrawShaderProperty(_TranslucencyStrengthDirect, new GUIContent("直射光强度", "模拟直射日光产生的散射，常见于冰川湖泊。"), 1);
                }
                
                EditorGUILayout.Space();
            }
            EditorGUILayout.EndFadeGroup();
        }

        private void DrawColor()
        {
            colorSection.DrawHeader(() => SwitchSection(colorSection));

            if (EditorGUILayout.BeginFadeGroup(colorSection.anim.faded))
            {
                EditorGUILayout.Space();

                UI.Material.DrawColorField(_BaseColor, true, UI.ChineseLabel(_BaseColor.displayName), "深水基础色，Alpha 通道控制透明度。");
                UI.Material.DrawColorField(_ShallowColor, true, UI.ChineseLabel(_ShallowColor.displayName), "浅水颜色，Alpha 通道控制透明度；Alpha 为 100% 时会遮挡焦散。");
                if (_ShadingMode.floatValue == 1 || _ShadingMode.hasMixedValue) //Advanced shading
                {
                    using (new EditorGUI.DisabledGroupScope(_RefractionOn.floatValue == 0 && !_RefractionOn.hasMixedValue))
                    {
                        DrawShaderProperty(_ColorAbsorption, new GUIContent(UI.ChineseLabel(_ColorAbsorption.displayName), "根据水深加深水下颜色，模拟水对光的吸收，使外观更真实。"));
                    }
                    if (_RefractionOn.floatValue == 0) EditorGUILayout.HelpBox("需要在水下效果区域启用折射。", MessageType.None);
                    
                    EditorGUILayout.Space();
                }
                
                //DrawShaderProperty(_Smoothness);
                //DrawShaderProperty(_Metallic);

                EditorGUILayout.Space();

                EditorGUILayout.LabelField("雾效与密度", EditorStyles.boldLabel);
                DrawShaderProperty(_FogSource, new GUIContent("深度来源", "绿色顶点色通道可减少水体视觉深度，使水看起来更浅。河流模式下则控制整体不透明度。"));
                if (_FogSource.floatValue == 0 || _FogSource.hasMixedValue)
                {
                    if (_DisableDepthTexture.floatValue > 0)
                    {
                        UI.DrawNotification("深度纹理未启用", MessageType.Warning);
                    }
                    using (new EditorGUI.DisabledGroupScope(_DisableDepthTexture.floatValue == 1f && !_DisableDepthTexture.hasMixedValue))
                    {
                        DrawShaderProperty(_DepthVertical, new GUIContent("视线深度", "沿摄像机视线测量水面到后方物体的距离，视线穿过的水越多则越不透明。"));
                        DrawShaderProperty(_DepthHorizontal, new GUIContent("垂直深度", "从水面垂直向下计算的密度，类似人工高度雾。"));
                    }   
                }
                
                EditorGUILayout.Space();

                DrawShaderProperty(_VertexColorTransparency, new GUIContent("顶点色透明度（G）", "绿色顶点色通道增加水体透明度，使其逐渐不可见。" +
                    "\n\n" +
                    "如果网格顶点颜色全部为白色，此材质可能完全不可见。"));
                
                using (new EditorGUI.DisabledGroupScope(_DisableDepthTexture.floatValue == 1f && !_DisableDepthTexture.hasMixedValue))
                {
                    UI.Material.DrawFloatField(_EdgeFade, "边缘淡化", "水面与不透明物体交界处逐渐淡出，需要启用深度纹理。");
                    _EdgeFade.floatValue = Mathf.Max(0f, _EdgeFade.floatValue);
                }
                EditorGUILayout.Space();

                UI.Material.DrawColorField(_HorizonColor, true, UI.ChineseLabel(_HorizonColor.displayName), "从水面望向地平线时的颜色。");
                DrawShaderProperty(_HorizonDistance, UI.ChineseLabel(_HorizonDistance.displayName));

                DrawShaderProperty(_WaveTint, new GUIContent(UI.ChineseLabel(_WaveTint.displayName), "根据波浪高度增加明暗色调，需要启用波浪功能。"));

                EditorGUILayout.Space();
            }
            EditorGUILayout.EndFadeGroup();
        }

        private void DrawNormals()
        {
            normalsSection.DrawHeader(() => SwitchSection(normalsSection));

            if (EditorGUILayout.BeginFadeGroup(normalsSection.anim.faded))
            {
                EditorGUILayout.Space();

                DrawShaderProperty(_NormalMapOn,  new GUIContent("启用", "为水面增加细小起伏，用于各种光照效果。"));
                
                EditorGUILayout.Space();

                if (_NormalMapOn.floatValue > 0f || _NormalMapOn.hasMixedValue)
                {
                    DrawTextureSelector(_BumpMap, ref normalMapTextures);

                    if (_RiverModeOn.floatValue > 0f || _RiverModeOn.hasMixedValue)
                    {
                        DrawTextureSelector(_BumpMapSlope, ref normalMapTextures);
                    }
                    
                    EditorGUILayout.LabelField("平铺与偏移", EditorStyles.boldLabel);
                    //UI.Material.DrawFloatTicker(_NormalTiling, tooltip:"Determines how often the texture repeats over the UV coordinates. Smaller values result in the texture being stretched larger, higher numbers means it becomes smaller");
                    UI.Material.DrawVector2Ticker(_NormalTiling, "平铺");

                    EditorGUI.indentLevel++;
                        UI.Material.DrawFloatTicker(_NormalSubTiling, "次级层（倍率）", "使用第二层贴图采样增加变化，此值控制该层速度。");
                    EditorGUI.indentLevel--;
                    UI.Material.DrawFloatTicker(_NormalSpeed, tooltip:"与常规面板中的动画速度相乘。控制纹理移动速度，负数表示反向移动。", showReverse:true);
                    EditorGUI.indentLevel++;
                        UI.Material.DrawFloatTicker(_NormalSubSpeed, "次级层（倍率）", tooltip: "第二层纹理采样的倍率。", showReverse:true);
                    EditorGUI.indentLevel--;
                    if (_RiverModeOn.floatValue > 0 && _NormalSubSpeed.floatValue < 0)
                    {
                        EditorGUILayout.HelpBox("河流模式已启用，负速度将产生逆流动画。", MessageType.None);
                    }
                    
                    EditorGUILayout.Space();

                    DrawShaderProperty(_DistanceNormalsOn, new GUIContent("远距离法线", "远处以更大尺度重新采样法线，增加少量计算以减少重复平铺痕迹。"));

                    if (_DistanceNormalsOn.floatValue > 0 || _DistanceNormalsOn.hasMixedValue)
                    {
                        DrawTextureSelector(_BumpMapLarge, ref normalMapTextures);

                        DrawShaderProperty(_DistanceNormalsTiling, "平铺");

                        UI.Material.DrawMinMaxSlider(_DistanceNormalsFadeDist, 0f, 500, "混合距离范围", tooltip:"距离摄像机的最小、最大效果混合范围。");
                    }
                }

                EditorGUILayout.Space();
            }
            EditorGUILayout.EndFadeGroup();
        }

        private void DrawUnderwater()
        {
            underwaterSection.DrawHeader(() => SwitchSection(underwaterSection));

            if (EditorGUILayout.BeginFadeGroup(underwaterSection.anim.faded))
            {
                EditorGUILayout.Space();

                EditorGUILayout.LabelField("焦散", EditorStyles.boldLabel);
                DrawShaderProperty(_CausticsOn, new GUIContent("已启用", "焦散是光线穿过水面并折射形成的光学效果。" +
                                                                           "\n\n可将静态焦散贴图投影到水面后方的不透明物体上，模拟这种效果。" +
                                                                           "\n\n开启高级着色后，点光源和聚光灯也能产生此效果。"));
                
                if (_CausticsOn.floatValue == 1 || _CausticsOn.hasMixedValue)
                {
                    DrawTextureSelector(_CausticsTex, ref causticsTextures);

                    UI.Material.DrawFloatField(_CausticsBrightness, "亮度", "入射光强度决定效果可见程度，此参数为倍率。");
                    if(!_CausticsBrightness.hasMixedValue) _CausticsBrightness.floatValue = Mathf.Max(0, _CausticsBrightness.floatValue);
                    
                    DrawShaderProperty(_EnableDirectionalCaustics, new GUIContent("方向投影", "沿主方向光投射焦散，还需在渲染功能中启用对应选项。" +
                                                                                                            "\n\n需要额外三次深度纹理采样重建水下几何体法线，若性能紧张可禁用。"));
                    DrawRenderFeatureNotification();

                    using (new EditorGUI.DisabledGroupScope((_DisableDepthTexture.floatValue == 1f && _CausticsOn.floatValue == 1f)))
                    {
                        if (renderFeature && _EnableDirectionalCaustics.floatValue > 0)
                        {
                            UI.DrawNotification(renderFeature.allowDirectionalCaustics == false, "渲染功能中未启用方向光焦散", MessageType.Warning);
                        }
                    }
                    
                    EditorGUILayout.Separator();
                    
                    DrawShaderProperty(_CausticsChromance, new GUIContent(UI.ChineseLabel(_CausticsChromance.displayName), "在灰度和 RGB 彩色焦散之间混合。"));
                    DrawShaderProperty(_CausticsDistortion, new GUIContent(UI.ChineseLabel(_CausticsDistortion.displayName), "根据法线贴图扭曲焦散。"));
                    
                    EditorGUILayout.Space();
                    
                    UI.Material.DrawFloatTicker(_CausticsTiling);
                    UI.Material.DrawFloatTicker(_CausticsSpeed);
                }
                if (_FogSource.floatValue == 1f && _CausticsOn.floatValue == 1f)
                {
                    UI.DrawNotification("由于禁用了深度纹理，焦散会投影到水面本身。", MessageType.None);
                    
                    UI.DrawNotification(_DisableDepthTexture.floatValue == 1 && !_DisableDepthTexture.hasMixedValue, "\n深度纹理已禁用，水体无法计算浅水区域，焦散可能不可见。\n\n可启用顶点色透明度，手动绘制浅水。\n", "启用", () => _FogSource.floatValue = 1);
                }

                EditorGUILayout.Space();

                EditorGUILayout.LabelField("折射", EditorStyles.boldLabel);
                DrawShaderProperty(_RefractionOn, new GUIContent("已启用", "模拟光线穿过起伏水面时造成的水下画面扭曲。"));

                if (_RefractionOn.floatValue == 1f || _RefractionOn.hasMixedValue)
                {
                    if (UniversalRenderPipeline.asset)
                    {
                        UI.DrawNotification(UniversalRenderPipeline.asset.opaqueDownsampling != Downsampling.None, "不透明纹理分辨率较低，水体可能模糊。");
                    }
                    
                    if (_NormalMapOn.floatValue == 0f && _WavesOn.floatValue == 0f)
                    {
                        UI.DrawNotification("法线和波浪关闭时，折射效果较弱。", MessageType.Warning);
                    }
                    
                    DrawShaderProperty(_RefractionStrength, new GUIContent("强度", "注意：扭曲强度也受法线贴图强度影响。"), 0);
                    if (_ShadingMode.floatValue == 1f || _ShadingMode.hasMixedValue)
                    {
                        DrawShaderProperty(_RefractionChromaticAberration, new GUIContent("最大色散", 
                            "在折射最强处产生类似棱镜的彩虹色散，控制基于折射强度的最大偏移。\n\n可能与水下雾产生视觉差异。"));
                    }
                }
                else
                {
                    if (underwaterRenderingInstalled && _ShadingMode.floatValue > 0.5)
                    {
                        UI.DrawNotification("【水下渲染】建议保持折射开启，以正确显示水面上方的物体。", MessageType.Warning);
                    }
                }
                
                if (underwaterRenderingInstalled)
                {
                    EditorGUILayout.Space();

                    EditorGUILayout.LabelField("水下水面渲染", EditorStyles.boldLabel);
                    DrawShaderProperty(_UnderwaterSurfaceSmoothness, new GUIContent("表面平滑度", "控制从水下看水面以上物体的扭曲程度。"));
                    DrawShaderProperty(_UnderwaterRefractionOffset, new GUIContent("折射偏移", "在摄像机上方形成可见空气的圆形范围，并向外偏移。"));
                    DrawShaderProperty(_UnderwaterReflectionStrength, new GUIContent("反射强度", "控制渲染反射的可见程度。"));
                }

                EditorGUILayout.Space();
            }
            EditorGUILayout.EndFadeGroup();
        }

        private void DrawFoam()
        {
            foamSection.DrawHeader(() => SwitchSection(foamSection));
            
            if (EditorGUILayout.BeginFadeGroup(foamSection.anim.faded))
            {
                EditorGUILayout.Space();
                
                DrawShaderProperty(_FoamOn, new GUIContent("启用", "在水面绘制交叉动画泡沫纹理。"));
                if (_FoamOn.floatValue > 0 || _FoamOn.hasMixedValue)
                {
                    UI.Material.DrawColorField(_FoamColor, true, "颜色", "泡沫颜色，Alpha 控制不透明度。");
                    
                    DrawTextureSelector(_FoamTex, ref foamTextures);

                    EditorGUILayout.LabelField("应用方式", EditorStyles.boldLabel);
                    DrawShaderProperty(_VertexColorFoam, new GUIContent("顶点色绘制（A）", "使用顶点色 Alpha 通道添加泡沫。"));
                    
                    DrawShaderProperty(_FoamBaseAmount, new GUIContent("基础量", "添加均匀分布的基础泡沫量。"));
                    DrawShaderProperty(_FoamCrestMinMaxHeight, new GUIContent(UI.ChineseLabel(_FoamCrestMinMaxHeight.displayName), "在指定的最小与最大波浪高度间添加泡沫。"));
                    
                    DrawShaderProperty(_FoamClipping, new GUIContent("裁剪", "根据纹理渐变逐步裁剪纹理。"));
                    DrawShaderProperty(_FoamStrength, new GUIContent("强度", "控制泡沫量。"));
                    
                    EditorGUILayout.Space();

                    EditorGUILayout.LabelField("气泡", EditorStyles.boldLabel);

                    DrawShaderProperty(_FoamBubblesSpread, new GUIContent("扩散", "混合泡沫纹理的绿色通道，即模糊后的泡沫纹理。"));
                    DrawShaderProperty(_FoamBubblesStrength, new GUIContent("强度", "混合泡沫纹理的绿色通道，即模糊后的泡沫纹理。"));
                    
                    EditorGUILayout.Space();

                    EditorGUILayout.LabelField("平铺与偏移", EditorStyles.boldLabel);
                    //UI.Material.DrawFloatTicker(_FoamTiling, tooltip:"Determines how often the texture repeats over the UV coordinates. Smaller values result in the texture being stretched larger, higher numbers means it becomes smaller");
                    UI.Material.DrawVector2Ticker(_FoamTiling, "平铺");
                    EditorGUI.indentLevel++;
                    UI.Material.DrawFloatTicker(_FoamSubTiling, "次级层（倍率）", "使用第二层贴图采样增加变化，此值控制该层速度。");
                    EditorGUI.indentLevel--;
                    UI.Material.DrawFloatTicker(_FoamSpeed, tooltip:"与常规面板中的动画速度相乘。控制纹理移动速度，负数表示反向移动。", showReverse:true);
                    EditorGUI.indentLevel++;
                    UI.Material.DrawFloatTicker(_FoamSubSpeed, "次级层（倍率）", tooltip:"第二层纹理采样的倍率。", showReverse:true);
                    EditorGUI.indentLevel--;
                    if (_RiverModeOn.floatValue > 0 && _FoamSubSpeed.floatValue < 0)
                    {
                        EditorGUILayout.HelpBox("河流模式已启用，负速度将产生逆流动画。", MessageType.None);
                    }
                    EditorGUILayout.Space();

                    if (_RiverModeOn.floatValue > 0 || _RiverModeOn.hasMixedValue)
                    {
                        EditorGUILayout.LabelField("河流斜坡", EditorStyles.boldLabel);
                        DrawTextureSelector(_SlopeFoamTex, ref foamTextures);
                        DrawShaderProperty(_SlopeFoam, new GUIContent(UI.ChineseLabel(_SlopeFoam.displayName), "控制斜坡上的水面泡沫量。"));
                        EditorGUILayout.Space();
                    }

                    EditorGUILayout.LabelField("远距离泡沫", EditorStyles.boldLabel);

                    DrawShaderProperty(_FoamDistanceOn, new GUIContent("启用", "在指定视距混合第二层泡沫，减少平铺痕迹，但增加着色计算。"));

                    if (_FoamDistanceOn.floatValue > 0 || _FoamDistanceOn.hasMixedValue)
                    {
                        DrawShaderProperty(_DistanceFoamFadeDist, "淡入淡出起止距离");
                        UI.Material.DrawFloatTicker(_DistanceFoamTiling, "平铺倍率", tooltip:"控制纹理在 UV 中的重复次数；值越小纹理越大，值越大纹理越小。");
                    }

                    EditorGUILayout.Space();
                    
                    if (dynamicEffectsInstalled && (_ReceiveDynamicEffectsFoam.floatValue > 0.5 || _ReceiveDynamicEffectsFoam.hasMixedValue))
                    {
                        EditorGUILayout.LabelField("动态效果", EditorStyles.boldLabel);
                        
                        DrawTextureSelector(_FoamTexDynamic, ref foamTextures);
                        DrawShaderProperty(_FoamClippingDynamic, new GUIContent("裁剪", "根据纹理渐变逐步裁剪纹理。"));

                        EditorGUILayout.Separator();
                        
                        UI.Material.DrawFloatTicker(_FoamTilingDynamic, tooltip:"控制纹理在 UV 中的重复次数；值越小纹理越大，值越大纹理越小。");
                        EditorGUI.indentLevel++;
                        UI.Material.DrawFloatTicker(_FoamSubTilingDynamic, "次级层（倍率）", "使用第二层贴图采样增加变化，此值控制该层速度。");
                        EditorGUI.indentLevel--;
                        UI.Material.DrawFloatTicker(_FoamSpeedDynamic, tooltip:"与常规面板中的动画速度相乘。控制纹理移动速度，负数表示反向移动。", showReverse:true);
                        EditorGUI.indentLevel++;
                        UI.Material.DrawFloatTicker(_FoamSubSpeedDynamic, "次级层（倍率）", tooltip:"第二层纹理采样的倍率。", showReverse:true);
                        EditorGUI.indentLevel--;
                    }

                    EditorGUILayout.Space();

                    DrawShaderProperty(_FoamDistortion, new GUIContent(UI.ChineseLabel(_FoamDistortion.displayName), "根据波浪等产生的垂直位移扭曲泡沫。"));
                }

                EditorGUILayout.Space();
            }
            EditorGUILayout.EndFadeGroup();
        }

        private void DrawIntersection()
        {
            intersectionSection.DrawHeader(() => SwitchSection(intersectionSection));

            if (EditorGUILayout.BeginFadeGroup(intersectionSection.anim.faded))
            {
                EditorGUILayout.Space();
                
                DrawShaderProperty(_IntersectionFoamOn, new GUIContent("启用", "在物体与水面的交界处绘制动态泡沫。"));
                
                if (_IntersectionFoamOn.floatValue > 0 || _IntersectionFoamOn.hasMixedValue)
                {
                    EditorGUILayout.Space();
                    
                    DrawShaderProperty(_IntersectionSource, new GUIContent("渐变来源", null, "效果需要线性渐变来表示从交界点向水面延伸的距离。" +
                                                                                                    "\n\n此参数控制用于近似交界渐变信息的来源。"));
                    DrawShaderProperty(_IntersectionLength, new GUIContent(UI.ChineseLabel(_IntersectionLength.displayName), "距离物体或岸边的范围。"));
                    DrawShaderProperty(_IntersectionFalloff, new GUIContent(UI.ChineseLabel(_IntersectionFalloff.displayName), "衰减表示渐变过渡。"));
                    
                    EditorGUILayout.Separator();
                    
                    DrawShaderProperty(_IntersectionSharp, new GUIContent(UI.ChineseLabel(_IntersectionSharp.displayName)));
                    if (_IntersectionSharp.floatValue == 1f || _IntersectionSharp.hasMixedValue)
                    {
                        EditorGUI.indentLevel++;
                        DrawShaderProperty(_IntersectionClipping, new GUIContent(UI.ChineseLabel(_IntersectionClipping.displayName), "根据纹理渐变裁剪效果。"));
                        EditorGUI.indentLevel--;
                    }
                    
                    EditorGUILayout.Separator();
                    
                    if (_IntersectionSource.floatValue == 0 && _DisableDepthTexture.floatValue == 1f)
                    {
                        UI.DrawNotification("渲染面板中已禁用深度纹理。",
                            MessageType.Error);
                    }

                    
                    materialEditor.TextureProperty(_IntersectionNoise, "贴图（R=噪声）");
                    UI.Material.DrawColorField(_IntersectionColor, true, "颜色", "Alpha 通道控制不透明度。");
                    
                    EditorGUILayout.Separator();
                    
                    EditorGUILayout.LabelField("噪声平铺与速度", EditorStyles.boldLabel);

                    UI.Material.DrawFloatTicker(_IntersectionTiling, "平铺");
                    UI.Material.DrawFloatTicker(_IntersectionSpeed, "速度", "此值与常规面板的动画速度相乘。");

                    EditorGUILayout.Separator();

                    if (_NormalMapOn.floatValue > 0 || _NormalMapOn.hasMixedValue)
                    {
                        DrawShaderProperty(_IntersectionDistortion, new GUIContent("扭曲", "通过法线贴图偏移纹理采样。"));
                    }
                    
                    EditorGUILayout.Separator();
                    
                    EditorGUILayout.LabelField("涟漪", EditorStyles.boldLabel);
                    UI.Material.DrawFloatTicker(_IntersectionRippleDist, "频率", "交界范围内各条涟漪之间的距离。");
                    UI.Material.DrawFloatTicker(_IntersectionRippleSpeed,"速度", "涟漪移动速度。");
                    DrawShaderProperty(_IntersectionRippleStrength, new GUIContent("强度", "控制涟漪与效果混合的强度。"));
                }

                EditorGUILayout.Space();
            }
            EditorGUILayout.EndFadeGroup();
        }

        private void DrawLightReflections()
        {
            lightReflectionSection.DrawHeader(() => SwitchSection(lightReflectionSection));

            if (EditorGUILayout.BeginFadeGroup(lightReflectionSection.anim.faded))
            {
                EditorGUILayout.Space();

                DrawShaderProperty(_SpecularReflectionsOn, new GUIContent("启用", 
                    "根据灯光、摄像机和水面的角度关系生成镜面反射。" +
                    "\n\n组合大小与扭曲参数可实现不同视觉风格。"));
                
                if (_SpecularReflectionsOn.floatValue > 0f || _SpecularReflectionsOn.hasMixedValue)
                {
                    EditorGUILayout.Space();

                    EditorGUILayout.LabelField("方向光", EditorStyles.boldLabel);

                    DrawShaderProperty(_SunReflectionStrength, new GUIContent("强度", "此值与太阳光强度相乘。"));
                    if (UniversalRenderPipeline.asset)
                    {
                        if(UniversalRenderPipeline.asset.supportsHDR == false) EditorGUILayout.HelpBox("注意：当前渲染管线资产未启用 HDR。", MessageType.None);
                    }
                    if(!_SunReflectionStrength.hasMixedValue) _SunReflectionStrength.floatValue = Mathf.Max(0, _SunReflectionStrength.floatValue);
                    
                    DrawShaderProperty(_SunReflectionSize, new GUIContent("大小", "控制反射高光的宽度。"));
                    DrawShaderProperty(_SunReflectionSharp, new GUIContent("锐利度", "提高反射边缘的锐利程度。"));
                    DrawShaderProperty(_SunReflectionDistortion, new GUIContent("扭曲", "扭曲主要受法线贴图强度和波浪曲率影响。"));

                    if (_LightingOn.floatValue > 0f || _LightingOn.hasMixedValue)
                    {
                        EditorGUILayout.Space();

                        EditorGUILayout.LabelField("点光源与聚光灯", EditorStyles.boldLabel);

                        DrawShaderProperty(_PointSpotLightReflectionStrength, new GUIContent("强度", "此值与灯光强度相乘。"));
                        if (UniversalRenderPipeline.asset)
                        {
                            if(UniversalRenderPipeline.asset.supportsHDR == false) EditorGUILayout.HelpBox("注意：当前渲染管线资产未启用 HDR。", MessageType.None);
                        }
                        if(!_PointSpotLightReflectionStrength.hasMixedValue) _PointSpotLightReflectionStrength.floatValue = Mathf.Max(0, _PointSpotLightReflectionStrength.floatValue);
                        
                        DrawShaderProperty(_PointSpotLightReflectionSize, new GUIContent("大小", "点光源或聚光灯的镜面高光大小。"));
                        DrawShaderProperty(_PointSpotLightReflectionSharp, new GUIContent("锐利度", "提高反射边缘的锐利程度。"));
                        DrawShaderProperty(_PointSpotLightReflectionDistortion, new GUIContent("扭曲", "扭曲主要受法线贴图强度和波浪曲率影响。"));
                    }
                }

                EditorGUILayout.Space();
            }
            EditorGUILayout.EndFadeGroup();
        }
        
        private void DrawEnvironmentReflections()
        {
            environmentReflectionSection.DrawHeader(() => SwitchSection(environmentReflectionSection));

            if (EditorGUILayout.BeginFadeGroup(environmentReflectionSection.anim.faded))
            {
                EditorGUILayout.Space();

                DrawShaderProperty(_EnvironmentReflectionsOn, new GUIContent("启用", "启用天空盒、反射探针、屏幕空间反射和平面反射。"));
                
                var customReflection = RenderSettings.customReflectionTexture;

                if (_EnvironmentReflectionsOn.floatValue > 0 && RenderSettings.defaultReflectionMode == DefaultReflectionMode.Custom && !customReflection)
                {
                    UI.DrawNotification("光照设置的环境反射来源为 Custom，但未指定立方体贴图，可能看不到倒影。", MessageType.Warning);
                }
                
                UI.DrawNotification(_EnvironmentReflectionsOn.floatValue > 0 && QualitySettings.realtimeReflectionProbes == false && PlanarReflectionRenderer.Instances.Count == 0,
                    "质量设置中已禁用实时反射探针。", "启用", () =>
                    {
                        QualitySettings.realtimeReflectionProbes = true;
                    },MessageType.Error);

                EditorGUILayout.Space();

                if (_EnvironmentReflectionsOn.floatValue > 0 || _EnvironmentReflectionsOn.hasMixedValue)
                {
                    DrawShaderProperty(_ReflectionStrength, UI.ChineseLabel(_ReflectionStrength.displayName));
                    if (_LightingOn.floatValue > 0f || _LightingOn.hasMixedValue)
                    {
                        DrawShaderProperty(_ReflectionLighting, new GUIContent(UI.ChineseLabel(_ReflectionLighting.displayName), "反射图像通常不应再次计算光照；若反射不能实时更新，此项仍有帮助。控制光照对反射的影响程度。"));
                    }

                    EditorGUILayout.Space();

                    DrawShaderProperty(_ReflectionFresnel, new GUIContent(UI.ChineseLabel(_ReflectionFresnel.displayName), "根据观察角度和波浪曲率遮罩反射，模拟自然的菲涅尔效应。"));
                    DrawShaderProperty(_ReflectionDistortion, new GUIContent(UI.ChineseLabel(_ReflectionDistortion.displayName), "依据波浪法线和法线贴图扭曲反射。"));
                    DrawShaderProperty(_ReflectionBlur, new GUIContent(UI.ChineseLabel(_ReflectionBlur.displayName), "模糊反射探针，可用于较概括的颜色倒影。"));

                    EditorGUILayout.Space();

                    DrawShaderProperty(_ScreenSpaceReflectionsEnabled, new GUIContent(UI.ChineseLabel(_ScreenSpaceReflectionsEnabled.displayName), "此技术根据屏幕中已显示的画面模拟反射。 " +
                                                                                                                                  "\nSSR 使用不透明纹理和水面曲率计算反射，无需重新渲染整个场景。 " +
                                                                                                                                  "\n\n" +
                                                                                                                                  "相较完整反射，它以较少的性能消耗改善画质，但屏幕外物体可能无法完整反射或出现瑕疵。" +
                                                                                                                                  "\n因为 SSR 仅能使用摄像机当前视角中的信息。" +
                                                                                                                                  "\n\nSSR 无法计算反射时将回退使用反射探针。"));

                    UI.DrawNotification(
                        UniversalRenderPipeline.asset.supportsCameraOpaqueTexture == false && (_ScreenSpaceReflectionsEnabled.floatValue > 0),
                        "不透明纹理已禁用，此效果需要该纹理。",
                        "启用",
                        StylizedWaterEditor.EnableOpaqueTexture,
                        MessageType.Error);

                    if (renderFeature)
                    {
                        UI.DrawNotification(renderFeature.screenSpaceReflectionSettings.allow == false, "当前渲染功能中禁用了屏幕空间反射。");
                    }
                    else
                    {
                        UI.DrawNotification(_ScreenSpaceReflectionsEnabled.floatValue > 0.5, "默认渲染器尚未配置渲染功能，屏幕空间反射将无效。", MessageType.Warning);
                    }

                    EditorGUILayout.Space();

                    EditorGUILayout.LabelField($"场景中的平面反射渲染器：{PlanarReflectionRenderer.Instances.Count}", EditorStyles.miniLabel);
                    if (PlanarReflectionRenderer.Instances.Count > 0)
                    {
                        using (new EditorGUILayout.VerticalScope(EditorStyles.textArea))
                        {
                            foreach (PlanarReflectionRenderer r in PlanarReflectionRenderer.Instances)
                            {
                                using (new EditorGUILayout.HorizontalScope())
                                {
                                    EditorGUILayout.LabelField(r.name);
                                    if (GUILayout.Button("选择"))
                                    {
                                        Selection.activeGameObject = r.gameObject;
                                    }
                                }
                            }
                        }
                    }

                    EditorGUILayout.Space();
                }
            }
            EditorGUILayout.EndFadeGroup();
        }

        private void DrawWaves()
        {
            wavesSection.DrawHeader(() => SwitchSection(wavesSection));
            
            if (EditorGUILayout.BeginFadeGroup(wavesSection.anim.faded))
            {
                EditorGUILayout.Space();

                DrawShaderProperty(_WavesOn, "启用");
                
                EditorGUILayout.Space();
                
                if (_WavesOn.floatValue == 1 || _WavesOn.hasMixedValue)
                {
                    DrawShaderProperty(_WaveProfile, "波浪配置");
                    //EditorGUILayout.LabelField(AssetDatabase.GetAssetPath(_WaveProfile.textureValue), EditorStyles.miniLabel);
                    EditorGUI.indentLevel++;
                    UI.Material.DrawIntSlider(_WaveMaxLayers, tooltip:"限制参与计算的最大波浪层数。");
                    EditorGUI.indentLevel--;
                    
                    EditorGUILayout.Space();
                    
                    UI.Material.DrawFloatTicker(_WaveSpeed, label: "速度倍率");
                    UI.Material.DrawFloatTicker(_WaveFrequency, label: "波长倍率");
                    
                    EditorGUILayout.Space();
                    
                    EditorGUILayout.LabelField("顶点位移", EditorStyles.boldLabel);
                    DrawShaderProperty(_WaveHeight, new GUIContent(UI.ChineseLabel(_WaveHeight.displayName), "缩放波浪振幅，同时缩放法线强度。"));
                    EditorGUI.indentLevel++;
                    DrawShaderProperty(_VertexColorWaveFlattening, new GUIContent("顶点色压平波浪（B）",
                        "蓝色顶点色通道用于压平波浪。"));
                    EditorGUI.indentLevel--;
                    DrawShaderProperty(_WaveSteepness, new GUIContent(UI.ChineseLabel(_WaveSteepness.displayName), "控制波峰锐度，值过高时顶点可能重叠，同时产生水平位移。"));

                    EditorGUILayout.Space();
                    
                    EditorGUILayout.LabelField("着色", EditorStyles.boldLabel);

                    if (_FlatShadingOn.floatValue < 0.5)
                    {
                        DrawShaderProperty(_WaveNormalStr, new GUIContent(UI.ChineseLabel(_WaveNormalStr.displayName), "法线会影响直射光和环境光下水面的曲率表现，关闭后水面会显得平坦。"));
                    }
                    
                    UI.Material.DrawMinMaxSlider(_WaveFadeDistance, 0f, 1000f, "淡出距离", "在指定起止距离之间淡出波浪，以减少远处平铺痕迹。");
                }

                EditorGUILayout.Space();
            }
            EditorGUILayout.EndFadeGroup();
        }

        private void DrawShaderProperty(MaterialProperty prop, string label, int indent = 0)
        {
            DrawShaderProperty(prop, new GUIContent(label), indent);
        }

        private void DrawShaderProperty(MaterialProperty prop, GUIContent content, int indent = 0)
        {
            if (!DrawLocalizedWaterEnum(prop, content, indent))
                materialEditor.ShaderProperty(prop, content, indent);

            if (UI.ExpandTooltips && content.tooltip != string.Empty)
            {
                EditorGUILayout.HelpBox(content.tooltip, MessageType.None);
            }
        }

        // Only the original non-keyword material enums. Values mirror the shader property metadata.
        private bool DrawLocalizedWaterEnum(MaterialProperty prop, GUIContent content, int indent)
        {
            string[] names;
            int[] values;
            switch (prop.name)
            {
                case "_Cull":
                    names = new[] { "双面", "背面", "正面" }; values = new[] { 0, 1, 2 }; break;
                case "_ShadingMode":
                    names = new[] { "性能优先", "外观优先" }; values = new[] { 0, 1 }; break;
                case "_WorldSpaceUV":
                    names = new[] { "网格 UV", "世界 XZ 投影" }; values = new[] { 0, 1 }; break;
                case "_FogSource":
                    names = new[] { "深度纹理", "顶点色（G）" }; values = new[] { 0, 1 }; break;
                case "_IntersectionSource":
                    names = new[] { "深度纹理", "顶点色（R）", "深度纹理与顶点色" }; values = new[] { 0, 1, 2 }; break;
                default: return false;
            }

            var options = System.Array.ConvertAll(names, item => new GUIContent(item));
            int oldIndent = EditorGUI.indentLevel;
            bool oldMixed = EditorGUI.showMixedValue;
            MaterialEditor.BeginProperty(prop);
            try
            {
                EditorGUI.indentLevel = oldIndent + indent;
                EditorGUI.showMixedValue = prop.hasMixedValue;
                EditorGUI.BeginChangeCheck();
                int selected = EditorGUILayout.IntPopup(content, (int)prop.floatValue, options, values);
                if (EditorGUI.EndChangeCheck())
                {
                    materialEditor.RegisterPropertyChangeUndo(content.text);
                    prop.floatValue = selected;
                }
            }
            finally
            {
                EditorGUI.showMixedValue = oldMixed;
                EditorGUI.indentLevel = oldIndent;
                MaterialEditor.EndProperty();
            }
            return true;
        }

        private void DrawTextureSelector(MaterialProperty prop, ref List<Texture2D> textures)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                materialEditor.TextureProperty(prop, UI.ChineseLabel(prop.displayName));

                GUILayout.Space(-2);

                if (GUILayout.Button(new GUIContent("▼", "选择贴图"), GUILayout.Height(65f), GUILayout.Width(21)))
                {
                    GenericMenu menu = new GenericMenu();

                    for (int i = 0; i < textures.Count; i++)
                    {
                        Texture2D tex = textures[i];
                        menu.AddItem(new GUIContent(textures[i].name, textures[i]), prop.textureValue && prop.textureValue == tex, () =>
                        {
                            prop.textureValue = tex;
                        });
                    }

                    menu.ShowAsContext();
                }
            }
        }
        
        private void SwitchSection(UI.Material.Section target)
        {
            foreach (var section in sections)
            {
                section.Expanded = (target == section) && !section.Expanded;
                //section.Expanded = true;
            }
        }
        #endregion

        private void UpgradeObsoleteProperties(Material material)
        {
            bool upgraded = false;
            float _VertexColorDepth = GetLegacyFloatProperty(material, "_VertexColorDepth");
            
            //Any material not yet upgraded would have this property...
            if (_VertexColorDepth >= 0)
            {
                upgraded = true;
                
                _VertexColorTransparency.floatValue = _VertexColorDepth;
                
                DeleteFloatProperty(material, "_VertexColorDepth");
            }
            
            float _ReceiveDynamicEffects = GetLegacyFloatProperty(material, "_ReceiveDynamicEffects");

            if (_ReceiveDynamicEffects > 0)
            {
                upgraded = true;
                
                _ReceiveDynamicEffectsHeight.floatValue = _ReceiveDynamicEffects;
                
                DeleteFloatProperty(material, "_ReceiveDynamicEffects");
            }
            
            if(upgraded)Debug.Log($"[Stylized Water 3] {material.name} upgraded to v3.0.3+ format");
        }
        
        private float GetLegacyFloatProperty(Material mat, string name)
        {
            SerializedObject materialObj = new SerializedObject(mat);
            
            //Note: Vectors are actually stored as colors
            SerializedProperty floatProperties = materialObj.FindProperty("m_SavedProperties.m_Floats");

            float prop = Mathf.NegativeInfinity;
            
            if (floatProperties != null && floatProperties.isArray) 
            {
                for (int j = floatProperties.arraySize-1; j >= 0; j--) 
                {
                    string propName = floatProperties.GetArrayElementAtIndex(j).displayName;

                    if (propName == name)
                    {
                        SerializedProperty val = floatProperties.GetArrayElementAtIndex(j).FindPropertyRelative("second");
                        
                        #if SWS_DEV
                        Debug.Log($"Found obsolete property \"{propName}\" with value: {val.floatValue} on material \"{mat.name}\"");
                        #endif

                        return val.floatValue;
                    }
                }
            }

            return prop;
        }
        
        private void DeleteFloatProperty(Material mat, string name)
        {
            SerializedObject materialObj = new SerializedObject(mat);
            
            SerializedProperty floatProperties = materialObj.FindProperty("m_SavedProperties.m_Floats");
            
            if (floatProperties != null && floatProperties.isArray) 
            {
                for (int j = floatProperties.arraySize-1; j >= 0; j--) 
                {
                    string propName = floatProperties.GetArrayElementAtIndex(j).displayName;

                    if (propName == name) 
                    {
                        floatProperties.DeleteArrayElementAtIndex(j);
                        materialObj.ApplyModifiedProperties();
                        
                        EditorUtility.SetDirty(mat);
                        
                        #if SWS_DEV
                        Debug.Log($"Deleted obsolete material property: {name}");
                        #endif
                    }
                }
            }
        }
#else
        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] props)
        {
            UI.DrawNotification("未安装通用渲染管线（URP）v" + AssetInfo.MIN_URP_VERSION + " 或更高版本。", MessageType.Error);
        }
#endif
    }
}