// Stylized Water 3 by Staggart Creations (http://staggart.xyz)
// COPYRIGHT PROTECTED UNDER THE UNITY ASSET STORE EULA (https://unity.com/legal/as-terms)
//    • Copying or referencing source code for the production of new asset store, or public, content is strictly prohibited!
//    • Uploading this file to a public repository will subject it to an automated DMCA takedown request.

using UnityEditor.AssetImporters;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace StylizedWater3
{
    [ScriptedImporter(TemplateParser.SHADER_GENERATOR_VERSION_MAJOR + TemplateParser.SHADER_GENERATOR_MINOR + TemplateParser.SHADER_GENERATOR_PATCH, TARGET_FILE_EXTENSION, 0)]
    public class WaterShaderImporter : ScriptedImporter
    {
        private const string TARGET_FILE_EXTENSION = "watershader3";
        private const string ICON_NAME = "water-shader-icon";
        
        [Tooltip("可从外部文本文件读取模板，而不是在本文件中存储模板。" +
                 "\n若要复制资产并仅略微修改导入设置，可使用此选项。")]
        [SerializeField] public LazyLoadReference<Object> template;

        [Space]

        public WaterShaderSettings settings = new WaterShaderSettings();

        /// <summary>
        /// File paths of any file this shader depends on. This list will be populated with any "#include" paths present in the template
        /// Registering these as dependencies is required to trigger the shader to recompile when these files are changed
        /// </summary>
        //[NonSerialized] //Want to keep these serialized. Will differ per-project, which also causes the file to appear as changed for every project when updating the asset (this triggers a re-import)
        public List<string> dependencies = new List<string>();

        [Serializable]
        //Keep track of what was being compiled in
        //Used to detect discrepencies between the project state, and the compiled shader
        public class ConfigurationState
        {
            public bool underwaterRendering;
            public bool dynamicEffects;
            public Integrations.FogAssets fogIntegration;
            public Integrations.RenderingAssets renderingIntegration;

            public void Reset()
            {
                underwaterRendering = false;
                dynamicEffects = false;
                fogIntegration = (Integrations.FogAssets.None);
                renderingIntegration = (Integrations.RenderingAssets.None);
            }
        }
        public ConfigurationState configurationState = new ConfigurationState();
        
        public string GetTemplatePath()
        {
            return template.isSet ? AssetDatabase.GetAssetPath(template.asset) : assetPath;
        }

        private void OnValidate()
        {
            if(settings.shaderName == string.Empty) settings.shaderName = $"{Application.productName} ({DateTime.Now.Ticks})";
        }

        public override void OnImportAsset(AssetImportContext context)
        {
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(context.assetPath);
            //if (shader != null) ShaderUtil.ClearShaderMessages(shader);

            string templatePath = GetTemplatePath();

            if (templatePath == string.Empty)
            {
                Debug.LogError("Failed to import water shader, template file path is null. It possibly hasn't been imported first?", shader);
                return;
            }
            
            #if SWS_DEV
            Stopwatch sw = new Stopwatch();
            sw.Start();
            #endif
            
            string[] lines = File.ReadAllLines(templatePath);

            if (lines.Length == 0)
            {
                Debug.LogError("Failed to generated water shader. Template or file content is empty (or wasn't yet imported)...");
                return;
            }

            dependencies.Clear();

            configurationState.Reset();
            
            string shaderLab = TemplateParser.CreateShaderCode(context.assetPath, ref lines, this, false);
            
            Shader shaderAsset = ShaderUtil.CreateShaderAsset(shaderLab, true);
            
            int passCount = shaderAsset.passCount;

            ShaderInfo shaderInfo = ShaderUtil.GetShaderInfo(shaderAsset);
            ShaderData shaderData = ShaderUtil.GetShaderData(shaderAsset);
            
            //Unity will always create 3 base passes: Unnamed, DepthNormalsOnly & DepthOnly
            if (shaderInfo.hasErrors && shaderData.GetSubshader(0).GetPass(0).Name.Contains("Unnamed"))
            {
                Debug.LogError($"Failed to compile water shader at {context.assetPath}. It contains no passes. " +
                               $"This may happen if the shader file was imported while one or more script compile errors were present, or moving the Stylized Water 3 folder, or the meta-file was deleted. Resulting in all configurations getting wiped. To resolve this, re-import the file from the Package Manager.");
                return;
            }
            ShaderUtil.RegisterShader(shaderAsset);
            
            Texture2D thumbnail = Resources.Load<Texture2D>(ICON_NAME);
            if(!thumbnail) thumbnail = EditorGUIUtility.IconContent("ShaderImporter Icon").image as Texture2D;
            
            context.AddObjectToAsset("MainAsset", shaderAsset, thumbnail);
            context.SetMainObject(shaderAsset);
            
            //Do not attempt to create a tessellation variant for the underwater post-effect shaders
            if (settings.type == WaterShaderSettings.ShaderType.WaterSurface)
            {
                //Re-read the original template again
                lines = File.ReadAllLines(templatePath);
                shaderLab = TemplateParser.CreateShaderCode(context.assetPath, ref lines, this, true);

                Shader tessellation = ShaderUtil.CreateShaderAsset(shaderLab, true);
                //ShaderUtil.RegisterShader(tessellation);
                
                context.AddObjectToAsset("Tessellation", (Object)tessellation, thumbnail);
            }
            
            //Set up dependency, so that changes to the template triggers shaders to regenerate
            if (template.isSet && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(template, out var guid, out long _))
            {
                //Note: this strictly only works when adding the file path!
                //context.DependsOnArtifact(guid);
                
                dependencies.Insert(0, AssetDatabase.GUIDToAssetPath(guid));
            }

            //Dependencies are populated during the template parsing phase.
            foreach (string dependency in dependencies)
            {
                context.DependsOnSourceAsset(dependency);
            }
            
            #if SWS_DEV
            sw.Stop();
            //Debug.Log($"Imported \"{Path.GetFileNameWithoutExtension(assetPath)}\" water shader in {sw.Elapsed.Milliseconds}ms. With {dependencies.Count} dependencies.", shader);
            #endif
        }
        
        public bool RequiresRecompilation(out string message)
        {
            var underwaterInstalled = configurationState.underwaterRendering == StylizedWaterEditor.UnderwaterRenderingInstalled();
            var dynamicEffectsInstalled = configurationState.dynamicEffects == StylizedWaterEditor.DynamicEffectsInstalled();
            var fogIntegrationMatches = configurationState.fogIntegration == GetFogIntegration().asset;
            var renderingIntegrationMatches = configurationState.renderingIntegration == GetRenderingIntegration().asset;

            bool isValid = underwaterInstalled && dynamicEffectsInstalled && fogIntegrationMatches && renderingIntegrationMatches;

            message = string.Empty;
            
            if (isValid == false)
            {
                if (!underwaterInstalled) message += "\nUnderwater Rendering extension installed, but not activated";
                if (!dynamicEffectsInstalled) message += "\nDynamic Effects extension installed, but not activated";
                if (!fogIntegrationMatches) message += $"\n\nFog integration does not match.\nInstalled: {configurationState.fogIntegration} - Detected in project: {GetFogIntegration().name}";
                if (!renderingIntegrationMatches) message += $"\n\nRendering integration does not match.\nInstalled: {configurationState.renderingIntegration} - Detected in project: {GetRenderingIntegration().name}";
            }
            
            return !isValid;
        }

        public void Reimport()
        {
            this.SaveAndReimport();
        }

        public void ClearCache(bool recompile = false)
        {
            var objs = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            
            foreach (var obj in objs)
            {
                if (obj is Shader)
                {
                    ShaderUtil.ClearShaderMessages((Shader)obj);
                    ShaderUtil.ClearCachedData((Shader)obj);
                    
                    if(recompile) AssetDatabase.ImportAsset(assetPath);
                    
                    #if SWS_DEV
                    Debug.Log($"Cleared cache for {obj.name}");
                    #endif
                }
            }
        }
        public void RegisterDependency(string dependencyAssetPath)
        {
            if (dependencyAssetPath.StartsWith("Packages/") == false)
            {
                string guid = AssetDatabase.AssetPathToGUID(dependencyAssetPath);

                if (guid == string.Empty)
                {
                    //Also throws an error for things like '#include_library "SurfaceModifiers/SurfaceModifiers.hlsl"', which are wrapped in an #ifdef. That's a false positive
                    //Debug.LogException(new Exception($"Tried to import \"{this.assetPath}\" with an missing dependency, supposedly at path: {dependencyAssetPath}."));
                    return;
                }
            }

            //Tessellation variant pass may run, causing the same dependencies to be registered twice, hence check first
            if(dependencies.Contains(dependencyAssetPath) == false) dependencies.Add(dependencyAssetPath);
        }
        
        //Handles correct behaviour when double-clicking a .watershader asset. Should open in the IDE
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

            if (target is Shader)
            {
                var path = AssetDatabase.GetAssetPath(id);
                
                if (Path.GetExtension(path) != "." + TARGET_FILE_EXTENSION) return false;

                string externalScriptEditor = ScriptEditorUtility.GetExternalScriptEditor();
                
                if (externalScriptEditor != "internal" && externalScriptEditor != string.Empty)
                {
                    InternalEditorUtility.OpenFileAtLineExternal(path, 0);
                }
                else
                {
                    Application.OpenURL("file://" + path);
                }
                
                return true;
            }
            
            return false;
        }

        public static WaterShaderImporter GetForShader(Shader shader)
        {
            return AssetImporter.GetAtPath(AssetDatabase.GetAssetOrScenePath(shader)) as WaterShaderImporter;
        }

        public Shader GetShader()
        {
            return AssetDatabase.LoadAssetAtPath<Shader>(assetPath);
        }

        [Serializable]
        public class Directive
        {
            public enum Type
            {
                [InspectorName("（无前缀）")]
                custom,
                [InspectorName("#include")]
                include,
                [InspectorName("#pragma")]
                pragma,
                [InspectorName("#include_with_pragmas")]
                include_with_pragmas,
                [InspectorName("#define")]
                define
            }
            [InspectorName("启用")]
            public bool enabled = true;
            [InspectorName("指令类型")]
            public Type type;
            [InspectorName("指令内容")]
            public string value;

            public Directive(Type _type, string _value)
            {
                this.type = _type;
                this.value = _value;
            }
        }

        public static string[] FindAllAssets()
        {
            DirectoryInfo directoryInfo = new DirectoryInfo(Application.dataPath);
            
            FileInfo[] fileInfos = directoryInfo.GetFiles("*." + TARGET_FILE_EXTENSION, SearchOption.AllDirectories);
            
            #if SWS_DEV
            //Debug.Log($"{fileInfos.Length} .{TARGET_FILE_EXTENSION} assets found");
            #endif

            string[] filePaths = new string[fileInfos.Length];

            for (int i = 0; i < filePaths.Length; i++)
            {
                filePaths[i] = fileInfos[i].FullName.Replace(@"\", "/").Replace(Application.dataPath, "Assets");
            }

            return filePaths;
        }
        
        #if SWS_DEV
        [MenuItem("SWS/Reimport water shaders")]
        #endif
        public static void ReimportAll()
        {
            string[] filePaths = FindAllAssets();
            foreach (var filePath in filePaths)
            {
                #if SWS_DEV
                //Debug.Log($"Reimporting: {filePath}");
                #endif
                AssetDatabase.ImportAsset(filePath);
            }
        }

        public Integrations.Integration<Integrations.FogAssets> GetFogIntegration()
        {
            return settings != null && settings.autoIntegration ? Integrations.GetFirstInstalledFogAsset() : Integrations.GetFogIntegration(settings.fogIntegration);
        }
        
        public Integrations.Integration<Integrations.RenderingAssets> GetRenderingIntegration()
        {
            return settings != null && settings.autoIntegration ? Integrations.GetFirstInstalledRenderingAsset() : Integrations.GetRenderingIntegration(settings.renderingIntegration);
        }

        [Serializable]
        public class WaterShaderSettings
        {
            [Flags]
            public enum TargetHardware
            {
                [InspectorName("无")]
                None = 0,
                [InspectorName("移动设备")]
                Mobile = 1,
                [InspectorName("移动 VR")]
                MobileVR = 2,
                [InspectorName("Switch 1")]
                Switch1 = 4,
                [InspectorName("Switch 2")]
                Switch2 = 8,
                MacOS = 16,
                [InspectorName("网页端")]
                Web = 32,
                PS4 = 64,
                PS5 = 128,
                [InspectorName("Xbox One")]
                XboxOne = 256,
            }
            [Tooltip("在选择菜单中显示的名称。")]
            public string shaderName;
            [Tooltip("在选择菜单中隐藏着色器，但仍可通过 Shader.Find() 查找。")]
            public bool hidden;
            public enum ShaderType
            {
                [InspectorName("水面")]
                WaterSurface,
                [InspectorName("后处理")]
                PostProcessing
            }
            public ShaderType type;
            [Tooltip("对指定硬件禁用高级着色模式以提升性能。移动平台由 Unity 内部判断（包括 Android/iOS）。")]
            public TargetHardware forceSimpleShadingOnHardware = TargetHardware.Mobile | TargetHardware.MobileVR | TargetHardware.Switch1 | TargetHardware.Switch2;
            
            [Tooltip("编译着色器前检查项目中的资产并启用对应兼容集成。")]
            public bool autoIntegration = true;
            public Integrations.FogAssets fogIntegration = Integrations.FogAssets.UnityFog;
            public Integrations.RenderingAssets renderingIntegration = Integrations.RenderingAssets.None;

            [Tooltip("支持原生灯光遮罩。默认禁用，以允许遮罩作为忽略水面的焦散投影器。")]
            public bool lightCookies = false;
            [Tooltip("点光源和聚光灯产生焦散。")]
            public bool additionalLightCaustics = false;
            public bool additionalLightTranslucency = true;
            [Tooltip("禁用时两个焦散纹理交叉动画。使用序列帧焦散纹理时请禁用此项。")]
            public bool singleCausticsLayer;
            
            public List<Directive> customIncludeDirectives = new List<Directive>();
            [FormerlySerializedAs("passes")]
            [Tooltip("添加到着色器模板中的渲染通道块。")]
            public Object[] additionalPasses = new Object[0];
        }
    }
}