using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.PackageManager.UI;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace StylizedWater3
{
    //Verifies any and all project settings and states
    public static class Installer
    {
        public class SetupItem
        {
            public MessageType state = MessageType.None;
            public string name;
            public string description;
            public string actionName;
            
            public Action action;

            public SetupItem(string name)
            {
                this.name = name;
            }
            
            public SetupItem(string name, MessageType state)
            {
                this.name = name;
                this.state = state;
            }
            

            public void ExecuteAction()
            {
                action.Invoke();
                action = null;

                if (state == MessageType.Error)
                {
                    m_errorCount--;
                }
                else if (state == MessageType.Warning)
                {
                    m_warningCount--;
                }

                state = MessageType.None;
                
                Installer.Initialize();
            }
        }
        
        [NoAutoStaticsCleanup]
        public static List<SetupItem> SetupItems = new List<SetupItem>();

        public static int ErrorCount
        {
            get => m_errorCount;
        }
        [NoAutoStaticsCleanup]
        private static int m_errorCount;
        public static int WarningCount
        {
            get => m_warningCount;
        }
        [NoAutoStaticsCleanup]
        private static int m_warningCount;
        
        public static bool HasError => ErrorCount > 0;

        [NoAutoStaticsCleanup]
        private static ShaderMessage[] shaderErrors;
        
        private static bool PerformedStartupCheck
        {
            get => SessionState.GetBool(AssetInfo.ASSET_ABRV + "_Installer_Started", false);
            set => SessionState.SetBool(AssetInfo.ASSET_ABRV + "_Installer_Started", value);
        }

        private static void AddItem(SetupItem item)
        {
            if (item.state == MessageType.Error) m_errorCount++;
            else if (item.state == MessageType.Warning) m_warningCount++;
            
            SetupItems.Add(item);
        }

        [InitializeOnLoadMethod]
        private static void InitializeOnStartup()
        {
            if(PerformedStartupCheck == false) Initialize();
            PerformedStartupCheck = true;
        }
        
        public static void Initialize()
        {
            SetupItems.Clear();
            m_errorCount = 0;
            m_warningCount = 0;

            if (Application.isBatchMode || BuildPipeline.isBuildingPlayer) return;

            SetupItem unityVersion = new SetupItem(AssetInfo.VersionChecking.GetUnityVersion());
            {
                AssetInfo.VersionChecking.CheckUnityVersion();

                unityVersion.state = MessageType.None;
                unityVersion.description = $"当前 Unity 版本应该兼容且受支持";
                
                
                //Too old
                if (AssetInfo.VersionChecking.compatibleVersion == false || AssetInfo.VersionChecking.supportedPatchVersion == false)
                {
                    unityVersion.state = MessageType.Error;
                    unityVersion.description = $"此 Unity 版本不兼容且不受支持，请升级至 <b>{AssetInfo.VersionChecking.MinRequiredUnityVersion}</b> 或更高版本。现有报错需在本地解决。";
                }
                else
                {
                    //Too broken
                    if (AssetInfo.VersionChecking.unityVersionType != AssetInfo.VersionChecking.UnityVersionType.Release)
                    {
                        unityVersion.state = MessageType.Warning;
                        unityVersion.description = "不支持 Unity Alpha 或预览版，不同测试版本可能出现着色器或脚本错误与警告。" +
                                                   "\n\n" +
                                                   "正式版发布后将验证兼容性，并视需要更新修复。";
                    }
                    
                    //Too risky
                    if (AssetInfo.VersionChecking.ltsVersion == false)
                    {
                        unityVersion.state = MessageType.Warning;
                        unityVersion.description = "不推荐也不支持非 LTS 版本。" +
                                                   "\n\n" +
                                                   "这些版本通常仅更新几个月，即使标注为受支持，也可能停止维护。" +
                                                   "\n\n" +
                                                   "强烈建议升级至或继续使用 LTS 版本。";
                    }

                    //Too new
                    if (AssetInfo.VersionChecking.supportedMajorVersion == false)
                    {
                        unityVersion.state = MessageType.Warning;
                        unityVersion.description = $"不支持当前 Unity 版本。插件可能有支持此版本的更新版，请查阅最新文档。";
                    }
                }
            }
            AddItem(unityVersion);

            AssetInfo.VersionChecking.CheckForUpdate();
            SetupItem assetVersion = new SetupItem($"插件版本（{AssetInfo.INSTALLED_VERSION}）");
            {
                //Testing
                //AssetInfo.VersionChecking.compatibleVersion = false;
                //AssetInfo.VersionChecking.alphaVersion = true;
                //AssetInfo.VersionChecking.UPDATE_AVAILABLE = false;
                
                if (AssetInfo.VersionChecking.UPDATE_AVAILABLE)
                {
                    assetVersion.state = MessageType.Info;
                    assetVersion.description = $"有新版本可用（v{AssetInfo.VersionChecking.LATEST_VERSION}）" +
                        "\n\n" +
                        "可以通过 Package Manager 更新插件，也请同时更新扩展。";

                    assetVersion.actionName = "打开包管理器";
                    assetVersion.action = AssetInfo.OpenInPackageManager;
                }
                else
                {
                    assetVersion.state = MessageType.None;
                    assetVersion.description = "已安装最新版本";
                }
            }
            AddItem(assetVersion);

            Extension[] extensions = Extension.installed;
            foreach (var extension in extensions)
            {
                //Debug.Log($"Extension {extension.name} has {extension.packageDependencies.Length} dependencies: {string.Join(", ", extension.packageDependencies)}");
                
                foreach (var dependency in extension.packageDependencies)
                {
                    if (IsInstalled(dependency) == false)
                    {
                        PackageInfo packageInfo = GetPackage(dependency);
                        
                        string requiredVersion = dependency.IndexOf('@') >= 0 ? "v"+ dependency.Substring(dependency.IndexOf('@') + 1) : "";
                        SetupItem extensionDependency = new SetupItem($"缺少软件包 {packageInfo.displayName} {requiredVersion}");
                        {
                            extensionDependency.state = MessageType.Error;
                            extensionDependency.description = $"扩展 <b>{extension.name}</b> 的功能依赖该软件包，请从包管理器安装。";
                            
                            extensionDependency.actionName = "安装";
                            extensionDependency.action = () =>
                            {
                                EditorUtility.DisplayDialog("警告","需要在导入此资产之前安装该软件包。" +
                                                                      "\n\n" +
                                                                      "使用该包的组件数据或依赖此包的资产可能已丢失或损坏。" +
                                                                      "\n\n" +
                                                                      "请从包管理器重新导入该资产以修复。" +
                                                                      "\n\n" +
                                                                      "以后请先阅读安装配置文档。", "确定");
                                InstallPackage(dependency);
                                extensionDependency.state = MessageType.None;
                            };
                            
                            AddItem(extensionDependency);
                        }
                    }
                }
            }

            SetupItem graphicsAPI = new SetupItem($"图形 API（{PlayerSettings.GetGraphicsAPIs(EditorUserBuildSettings.activeBuildTarget)[0].ToString()}）");
            {
                graphicsAPI.state = MessageType.None;
                graphicsAPI.description = $"兼容";
            }
            AddItem(graphicsAPI);
            
            SetupItem colorSpace = new SetupItem($"色彩空间（{PlayerSettings.colorSpace.ToString()}）");
            {
                if (PlayerSettings.colorSpace == ColorSpace.Linear)
                {
                    colorSpace.state = MessageType.None;
                    colorSpace.description = $"线性";
                }
                else
                {
                    colorSpace.state = MessageType.Warning;
                    colorSpace.description = $"此插件使用线性色彩空间制作，其他色彩空间下的水体颜色可能与预期不同。";
                }
            }
            AddItem(colorSpace);
            
            //Also counts non-script related errors!
            /*
            SetupItem compileErrors = new SetupItem("脚本编译");
            {
                ConsoleWindowUtility.GetConsoleLogCounts(out var errors, out var _, out var _);

                if (errors > 0)
                {
                    compileErrors.state = MessageType.Error;
                    compileErrors.description = "项目中存在一个或多个脚本编译错误。" +
                                                "\n\n" +
                                                "这些错误可能导致水体着色器无法工作，或组件和菜单选项消失。";
                }
                else
                {
                    compileErrors.state = MessageType.None;
                    compileErrors.description = "项目中没有脚本编译错误";
                }
                AddItem(compileErrors);
            }
            */
            
            SetupItem shaderCompiler = new SetupItem("着色器编译");
            {
                Shader defaultShader = ShaderConfigurator.GetDefaultShader();
                var shaderCompiled = defaultShader != null;
                
                //Shader object created
                if (shaderCompiled)
                {
                    shaderCompiler.state = MessageType.None;
                    shaderCompiler.description = "着色器编译成功，无错误";

                    shaderErrors = ShaderConfigurator.GetErrorMessages(defaultShader);

                    //Compiled with errors
                    if (shaderErrors != null && shaderErrors.Length > 0)
                    {
                        shaderCompiler.state = MessageType.Error;
                        shaderCompiler.description = "水体着色器存在一个或多个严重错误：\n";

                        for (int i = 0; i < shaderErrors.Length; i++)
                        {
                            shaderCompiler.description += "\n• " + $"{shaderErrors[i].message} (line:{shaderErrors[i].line})";
                        }

                        shaderCompiler.description += "\n\n这些消息可能有助于定位问题。";
                        
                        ConsoleWindowUtility.GetConsoleLogCounts(out var errors, out var _, out var _);

                        if (errors > shaderErrors.Length)
                        {
                            shaderCompiler.description += "\n\n控制台中的脚本编译错误可能阻止着色器编译！请先解决控制台报错。";
                        }
                        
                        shaderCompiler.actionName = "尝试重新编译";
                        shaderCompiler.action = () =>
                        {
                            string defaultShaderPath = AssetDatabase.GUIDToAssetPath(ShaderConfigurator.DEFAULT_SHADER_GUID);
                            AssetDatabase.ImportAsset(defaultShaderPath);
                        };
                    }
                    //Success
                    else
                    {
                        WaterShaderImporter importer = WaterShaderImporter.GetForShader(defaultShader);
                        if (importer == null)
                        {
                            shaderCompiler.state = MessageType.Error;
                            shaderCompiler.description = "未找到水体着色器导入器。请检查插件脚本和 .meta 文件后重新导入默认着色器。";
                            shaderCompiler.actionName = "重新导入";
                            shaderCompiler.action = () => AssetDatabase.ImportAsset(
                                AssetDatabase.GUIDToAssetPath(ShaderConfigurator.DEFAULT_SHADER_GUID),
                                ImportAssetOptions.ForceUpdate);
                        }
                        else if (importer.RequiresRecompilation(out var recompileMessage))
                        {
                            shaderCompiler.state = MessageType.Warning;
                            shaderCompiler.description = "水体着色器需要重新编译：" +
                                                         "\n" +
                                                         recompileMessage +
                                                         "\n";

                            shaderCompiler.actionName = "重新编译";
                            shaderCompiler.action = () =>
                            {
                                importer.Reimport();
                            };
                        }

                        //Shader is valid, but also check if any water meshes have a pink shader
                        {
                            Shader errorShader = Shader.Find("Hidden/InternalErrorShader");
                            List<Material> brokenWaterMaterials = new List<Material>();
                            
                            foreach (WaterObject obj in WaterObject.Instances)
                            {
                                if(obj.material == null) continue;

                                if (obj.material.shader == null)
                                {
                                    brokenWaterMaterials.Add(obj.material);
                                }
                                else if (obj.material.shader == errorShader)
                                {
                                    brokenWaterMaterials.Add(obj.material);
                                }
                            }

                            //Remove duplicates
                            brokenWaterMaterials = brokenWaterMaterials.Distinct().ToList();

                            if (brokenWaterMaterials.Count > 0)
                            {
                                SetupItem waterObjectShaderError = new SetupItem("材质无效的水体对象");
                                waterObjectShaderError.state = MessageType.Error;
                                waterObjectShaderError.description = "场景中存在材质无效的水体对象，可能显示为紫红色：";

                                for (int i = 0; i < brokenWaterMaterials.Count; i++)
                                {
                                    waterObjectShaderError.description += $"\n• {brokenWaterMaterials[i].name}";
                                }

                                waterObjectShaderError.description += "\n\n可能是着色器先前编译失败，Unity 因此给这些材质分配了错误着色器。";

                                waterObjectShaderError.actionName = "修复";
                                waterObjectShaderError.action = () =>
                                {
                                    for (int i = 0; i < brokenWaterMaterials.Count; i++)
                                    {
                                        brokenWaterMaterials[i].shader = defaultShader;
                                        
                                        EditorUtility.SetDirty(brokenWaterMaterials[i]);
                                    }
                                };

                                AddItem(waterObjectShaderError);
                            }
                        }
                    }
                }
                else
                {
                    shaderCompiler.state = MessageType.Error;
                    shaderCompiler.description = "着色器编译失败，请先解决项目中所有脚本编译错误。" +
                                                 "\n\n" +
                                                 "解决后重新导入插件。";
                }
                
                AddItem(shaderCompiler);
            }
            
            SetupItem renderFeature = new SetupItem("渲染功能");
            {
                PipelineUtilities.RenderFeatureMissing<StylizedWaterRenderFeature>(out ScriptableRendererData[] renderers);
                    
                if (renderers.Length > 0)
                {
                    renderFeature.state = MessageType.Error;
                    renderFeature.description = "以下渲染器尚未添加 Stylized Water 渲染功能：";

                    for (int i = 0; i < renderers.Length; i++)
                    {
                        renderFeature.description += $"\n• {renderers[i].name}";
                    }
                    
                    renderFeature.description += "\n\n使用这些渲染器时，以下功能不可用：\n" +
                                                 "\n• 方向光焦散" +
                                                 "\n• 屏幕空间反射" +
                                                 "\n• 水面贴花" +
                                                 "\n• 水面高度查询" +
                                                 "\n• 动态效果（如果已安装）" +
                                                 "\n• 水下渲染（如果已安装）";

                    renderFeature.description += "\n\n若项目有意禁用这些功能，可以忽略此警告。";
                    
                    renderFeature.actionName = "添加到渲染器";
                    renderFeature.action = () =>
                    {
                        for (int i = 0; i < renderers.Length; i++)
                        {
                            PipelineUtilities.AddRenderFeature<StylizedWaterRenderFeature>(renderers[i]);
                        }
                    };
                }
                else
                {
                    renderFeature.state = MessageType.None;
                    renderFeature.description = "所有渲染器均已配置渲染功能";

                    SetupItem renderGraph = new SetupItem("渲染图（Render Graph）", PipelineUtilities.RenderGraphEnabled() ? MessageType.None : MessageType.Error);
                    {
                        if (renderGraph.state == MessageType.Error)
                        {
                            renderGraph.description = "已禁用（兼容模式），渲染功能将无法使用！";
                            renderGraph.actionName = "启用";
                            renderGraph.action = () =>
                            {
                                PipelineUtilities.SetRenderGraphCompatibilityMode(false);
                            };
                        }
                        else
                        {
                            renderGraph.state = MessageType.None;
                            renderGraph.description = "渲染图已启用";
                        }

                        AddItem(renderGraph);
                    }
                    
                    SetupItem heightPrePass = new SetupItem("高度预通道");
                    {
                        StylizedWaterRenderFeature currentRenderFeature = StylizedWaterRenderFeature.GetDefault();

                        if (currentRenderFeature.heightPrePassSettings.enable)
                        {
                            heightPrePass.state = MessageType.None;
                            heightPrePass.description = "默认渲染器已启用";
                        }
                        else
                        {
                            heightPrePass.state = MessageType.Warning;
                            heightPrePass.description = "默认渲染器中已禁用，以下功能不可用：" + 
                                                        "\n • 水面贴花" +
                                                        "\n • GPU 高度回读";

                            heightPrePass.actionName = "启用";
                            heightPrePass.action = () =>
                            {
                                currentRenderFeature = StylizedWaterRenderFeature.GetDefault();
                                currentRenderFeature.heightPrePassSettings.enable = true;
                                
                                EditorUtility.SetDirty(currentRenderFeature);
                            };
                        }
                        
                        AddItem(heightPrePass);
                    }
                }

                AddItem(renderFeature);
            }
            
            SetupItem depthTexture = new SetupItem("深度纹理");
            {
                depthTexture.state = PipelineUtilities.IsDepthTextureOptionDisabledAnywhere(out var depthLessRenderers) ? MessageType.Warning : MessageType.None;

                if (depthTexture.state == MessageType.Warning)
                {
                    depthTexture.description = "以下渲染器未启用深度纹理：\n";

                    for (int i = 0; i < depthLessRenderers.Count; i++)
                    {
                        depthTexture.description += "• " + depthLessRenderers[i].name + "\n";
                    } 
                    depthTexture.description += "\n这会导致水下雾、焦散、折射等依赖深度的效果在某些画质或平台下无法显示；Android 上水体甚至可能不可见！";
                    
                    depthTexture.actionName = "启用";
                    depthTexture.action = () =>
                    {
                        PipelineUtilities.SetDepthTextureOnAllAssets(true);
                    };
                }
                else
                {
                    depthTexture.description = "所有渲染器均已启用";
                }
                AddItem(depthTexture);
            }
            
            SetupItem opaqueTexture = new SetupItem("折射支持");
            {
                opaqueTexture.state = PipelineUtilities.IsOpaqueTextureOptionDisabledAnywhere(out var opaqueLessRenderers) ? MessageType.Warning : MessageType.None;

                if (opaqueTexture.state == MessageType.Warning)
                {
                    opaqueTexture.description = "以下渲染器未启用不透明纹理：\n";

                    for (int i = 0; i < opaqueLessRenderers.Count; i++)
                    {
                        opaqueTexture.description += "• " + opaqueLessRenderers[i].name + "\n";
                    } 
                    opaqueTexture.description += "\n这会导致启用折射的水体发灰，无法显示水下物体的颜色！";
                    
                    opaqueTexture.actionName = "启用";
                    opaqueTexture.action = () =>
                    {
                        PipelineUtilities.SetOpaqueTextureOnAllAssets(true);
                    };
                }
                else
                {
                    opaqueTexture.description = "所有渲染器均已启用不透明纹理";

                    SetupItem opaqueDownsampled = new SetupItem("不透明纹理分辨率");
                    {
                        opaqueDownsampled.state = PipelineUtilities.IsOpaqueDownSampled(out var downsampledRenderers) ? MessageType.Warning : MessageType.None;

                        if (opaqueDownsampled.state == MessageType.Warning)
                        {
                            opaqueDownsampled.description = "以下渲染器的不透明纹理分辨率减半：\n";
                            for (int i = 0; i < downsampledRenderers.Count; i++)
                            {
                                opaqueDownsampled.description += "• " + downsampledRenderers[i].name + "\n";
                            } 
                            opaqueDownsampled.description += "\n这会使启用了折射的水体显示模糊！";
                            opaqueDownsampled.description += "\n\n水下渲染也会模糊，物体周围可能出现明显轮廓！";

                            opaqueDownsampled.actionName = "切换至全分辨率";
                            opaqueDownsampled.action = () =>
                            {
                                PipelineUtilities.DisableOpaqueDownsampling(downsampledRenderers);
                            };
                        }
                        else
                        {
                            opaqueDownsampled.description = "不透明纹理正在以全分辨率渲染";
                        }
                        
                        AddItem(opaqueDownsampled);
                    }
                }
                AddItem(opaqueTexture);
            }

            SetupItem depthMode = new SetupItem("深度渲染模式");
            {
                bool hasIncorrectRenderers = PipelineUtilities.IsDepthAfterTransparents(out List<UniversalRendererData> renderers);

                if (hasIncorrectRenderers)
                {
                    depthMode.state = MessageType.Warning;
                    depthMode.description = "以下渲染器配置为在透明材质之后渲染深度纹理：";

                    for (int i = 0; i < renderers.Count; i++)
                    {
                        depthMode.description += $"\n• {renderers[i].name}";
                    }

                    depthMode.description += "\n\n这可能导致水面异常半透明，或深度信息延迟一帧。";
                    
                    depthMode.actionName = "改为提前渲染";
                    depthMode.action = () =>
                    {
                        for (int i = 0; i < renderers.Count; i++)
                        {
                            renderers[i].copyDepthMode = CopyDepthMode.AfterOpaques;
                            EditorUtility.SetDirty(renderers[i]);
                        }
                    };
                }
                else
                {
                    depthMode.state = MessageType.None;
                    depthMode.description = "深度纹理先于透明材质渲染。";
                }
                AddItem(depthMode);
            }
            
            if (StylizedWaterEditor.DynamicEffectsInstalled())
            {
                SetupItem splinesPackage = new SetupItem("样条线（Splines）包");

                var splinesInstalled = true;
                
                #if !SPLINES
                splinesInstalled = false;
                #endif

                if (splinesInstalled)
                {
                    splinesPackage.state = MessageType.None;
                    splinesPackage.description = "已安装";
                }
                else
                {
                    splinesPackage.state = MessageType.Warning;
                    splinesPackage.description = "未安装 Splines 包，部分动态效果功能不可用。";

                    splinesPackage.actionName = "安装";
                    splinesPackage.action = () =>
                    {
                        InstallPackage("com.unity.splines");
                    };
                }
                AddItem(splinesPackage);
            }
            
            SetupItem reflectionProbes = new SetupItem("反射探针");
            {
                if (QualitySettings.realtimeReflectionProbes)
                {
                    reflectionProbes.state = MessageType.None;
                    reflectionProbes.description = "支持实时反射探针。";
                }
                else
                {
                    reflectionProbes.state = MessageType.Warning;
                    reflectionProbes.description = "质量设置中禁用了实时反射探针，演示场景中的水面反射可能显示为黑色。";
                    reflectionProbes.actionName = "启用";
                    reflectionProbes.action = () =>
                    {
                        QualitySettings.realtimeReflectionProbes = true;
                    };
                }

                AddItem(reflectionProbes);
            }

            SetupItem asyncShaderCompilation = new SetupItem("异步着色器编译");
            {
                if (EditorSettings.asyncShaderCompilation)
                {
                    asyncShaderCompilation.state = MessageType.None;
                    asyncShaderCompilation.description = "项目设置中已启用";
                }
                else
                {
                    asyncShaderCompilation.state = MessageType.Error;
                    asyncShaderCompilation.description = "项目设置中已禁用，尝试编译水体着色器时可能导致编辑器崩溃。";
                    
                    asyncShaderCompilation.actionName = "启用";
                    asyncShaderCompilation.action = () =>
                    {
                        EditorSettings.asyncShaderCompilation = true;
                    };
                }
                
                AddItem(asyncShaderCompilation);
            }

            if (WaterObject.Instances.Count > 0)
            {
                SetupItem waterLayer = new SetupItem("Water 图层上的水体对象");
                {
                    int waterLayerIndex = LayerMask.NameToLayer("Water");
                    
                    List<WaterObject> invalidObjects = new List<WaterObject>();
                    foreach (var obj in WaterObject.Instances)
                    {
                        if (obj.gameObject.layer != waterLayerIndex)
                        {
                            invalidObjects.Add(obj);
                        }
                    }
                    
                    var invalidObjCount = invalidObjects.Count;
                    if (invalidObjCount > 0)
                    {
                        waterLayer.state = MessageType.Warning;
                        waterLayer.description = $"有 {invalidObjCount} 个水体对象不在 Water 图层：";

                        foreach (var obj in invalidObjects)
                        {
                            waterLayer.description += $"\n• {obj.name}";
                        }
                        
                        waterLayer.description += "\n\n这些对象将无法用于高度查询。";
                        
                        waterLayer.actionName = "修复";
                        waterLayer.action = () =>
                        {
                            foreach (var obj in invalidObjects)
                            {
                                obj.gameObject.layer = waterLayerIndex;
                                
                                EditorUtility.SetDirty(obj);
                            }
                        };
                    }
                    else
                    {
                        waterLayer.state = MessageType.None;
                        waterLayer.description = "场景中所有水体对象均在 Water 图层";
                    }

                    AddItem(waterLayer);
                }
            }

            if (SceneView.lastActiveSceneView)
            {
                SetupItem sceneViewAnimations = new SetupItem("场景视图动画");
                
                if (SceneView.lastActiveSceneView.sceneViewState.alwaysRefreshEnabled == false)
                {
                    sceneViewAnimations.state = MessageType.Warning;
                    sceneViewAnimations.description = "场景视图中关闭了 Always Refresh（始终刷新），水面动画可能不连续。";

                    sceneViewAnimations.actionName = "启用";
                    sceneViewAnimations.action = () =>
                    {
                        SceneView.lastActiveSceneView.sceneViewState.alwaysRefresh = true;
                    };
                    AddItem(sceneViewAnimations);
                }
            }

            SetupItem canvasses = new SetupItem("世界空间画布");
            {
#if UNITY_6000_4_OR_NEWER
                Canvas[] canvi = Object.FindObjectsByType<UnityEngine.Canvas>();
#else
                Canvas[] canvi = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#endif

                int worldSpaceCanvasses = 0;
                for (int c = 0; c < canvi.Length; c++)
                {
                    Canvas canvas = canvi[c];

                    if (canvas.renderMode == RenderMode.WorldSpace && canvas.sortingOrder == 0) worldSpaceCanvasses++;
                }

                if (worldSpaceCanvasses > 0)
                {
                    canvasses.state = MessageType.Warning;
                    canvasses.description = $"有 {worldSpaceCanvasses} 个画布使用世界空间渲染，排序层级为 0。\n\n" +
                                            $"这可能导致水体覆盖画布，请将排序顺序设为 +1。";
                    
                    AddItem(canvasses);
                }
            };

            #if UNITY_6000_7_OR_NEWER || (UNITY_6000_6_OR_NEWER && URP_SCREEN_SPACE_REFLECTION)
            if(StylizedWaterEditor.UnderwaterRenderingInstalled())
            {
                URPDefaultVolumeProfileSettings defaultVolumeSettings = GraphicsSettings.GetRenderPipelineSettings<URPDefaultVolumeProfileSettings>();

                if (defaultVolumeSettings != null)
                {
                    ScreenSpaceReflectionVolumeSettings ssrSettings = defaultVolumeSettings.volumeProfile.components.Find(o => o is ScreenSpaceReflectionVolumeSettings) as ScreenSpaceReflectionVolumeSettings;

                    if (ssrSettings && ssrSettings.mode == ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesOnly)
                    {
                        SetupItem SSRUnderwater = new SetupItem("屏幕空间反射冲突");
                        {
                            SSRUnderwater.state = MessageType.Error;
                            SSRUnderwater.description =
                                "屏幕空间反射使用 OpaquesOnly（仅不透明物体）模式。" +
                                "\n\n" +
                                "这会导致水体也被渲染到不透明纹理中，水下渲染无法看到水面以上的物体（例如天空盒）。";

                            SSRUnderwater.actionName = "修复";
                            SSRUnderwater.action = () =>
                            {
                                EnumParameter<ScreenSpaceReflectionVolumeSettings.ReflectionMode> param = ssrSettings.mode;
                                param.value = ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesAndTransparents;
                                ssrSettings.mode = param;
                                
                                EditorUtility.SetDirty(ssrSettings);
                                VolumeManager.instance.OnVolumeProfileChanged(defaultVolumeSettings.volumeProfile);
                            };
                        }
                        AddItem(SSRUnderwater);
                    }
                }
            }
            #endif
            
            #if ENVIRO
            
            #endif
            

            /*
            //Test formatting
            SetupItem error = new SetupItem("错误");
            {
                error.state = MessageType.Error;
                error.description = "发生错误。";

                error.actionName = "修复";
                error.action = () =>
                {

                };
                AddItem(error);
            }

            SetupItem warnings = new SetupItem("警告");
            {
                warnings.state = MessageType.Warning;
                warnings.description = "Lorem Ipsum is simply dummy text of the printing and typesetting industry. Lorem Ipsum has been the industry's standard dummy text ever since the 1500s, when an unknown printer took a galley of type and scrambled it to make a type specimen book.";

                warnings.actionName = "启用";
                warnings.action = () =>
                {

                };
                AddItem(warnings);
            }
            */

            //Sort to display errors first, then warnings.
            SetupItems = SetupItems.OrderBy(o=> (o.state == MessageType.Info || o.state
                 == MessageType.None)).ToList();
        }

        public static void OpenWindowIfNeeded()
        {
            if (m_errorCount > 0 && Application.isBatchMode == false && BuildPipeline.isBuildingPlayer == false)
            {
                HelpWindow.ShowWindow(true);
            }
        }

        public static bool IsPackageManagerDisabled()
        {
            return Environment.GetCommandLineArgs().Any(arg => string.Equals(arg, "-noUpm", StringComparison.OrdinalIgnoreCase) || string.Equals(arg, "noUpm", StringComparison.OrdinalIgnoreCase));
        }
        
        public static PackageInfo GetPackage(string packageName)
        {
            if (IsPackageManagerDisabled())
            {
                Debug.LogWarning($"Failed to retrieve package {packageName} from Package Manager. Editor was launched using the -noUpm command line argument.");
                return null;
            }

            SearchRequest request = Client.Search(packageName);
                
            while (request.Status == StatusCode.InProgress) { /* Waiting... */ }

            if (request.Status == StatusCode.Failure)
            {
                Debug.LogError($"Failed to retrieve {packageName} package from Package Manager...");
                return null;
            }

            return request.Result[0];
        }
        
        private static void ParsePackageId(string packageId, out string packageName, out string minimumVersion)
        {
            packageName = packageId;
            minimumVersion = string.Empty;

            int versionSeparatorIndex = packageId.IndexOf('@');
            if (versionSeparatorIndex < 0)
            {
                return;
            }

            packageName = packageId.Substring(0, versionSeparatorIndex);
            minimumVersion = packageId.Substring(versionSeparatorIndex + 1);
            
            //Debug.Log($"Parsed package id {packageId} into {packageName} v{minimumVersion}");
        }
        
        public static bool IsInstalled(string packageId)
        {
            ParsePackageId(packageId, out string packageName, out string minimumVersion);

            ListRequest request = Client.List(true, true);

            while (!request.IsCompleted)
            {
                //Wait for Package Manager
            }

            if (request.Status != StatusCode.Success)
            {
                return false;
            }
            
            //Debug.Log($"Checking if package {packageName} v{minimumVersion} is installed");

            foreach (var package in request.Result)
            {
                if (package.name != packageName)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(minimumVersion))
                {
                    //Debug.Log($"{packageName} is installed (no minimum version specified)");
                    
                    return true;
                }

                var meetsVersionReq = IsVersionGreaterOrEqual(package.version, minimumVersion);

                if (meetsVersionReq)
                {
                    //Debug.Log($"{packageName} {minimumVersion} is installed...");
                    return true;
                }
            }
            
            //Debug.Log($"{packageName} is NOT installed...");
            
            return false;
        }
        
        private static bool IsVersionGreaterOrEqual(string currentVersion, string minimumVersion)
        {
            static string NormalizePackageVersion(string version)
            {
                int preReleaseIndex = version.IndexOf('-');
                if (preReleaseIndex >= 0)
                {
                    //version = version.Substring(0, preReleaseIndex);
                }

                return version;
            }
            
            Version installed = new Version(NormalizePackageVersion(currentVersion));
            Version minimum = new Version(NormalizePackageVersion(minimumVersion));
            
            //Debug.Log($"Checking if {installed}(installed) >= {minimum}(minimum)...");

            return installed >= minimum;
        }

        public static void InstallPackage(string id)
        {
            if (IsPackageManagerDisabled()) return;
            
            SearchRequest request = Client.Search(id, false);

            while (request.Status == StatusCode.InProgress)
            {
                /* Waiting... */
            }

            if (request.IsCompleted)
            {
                if (request.Result == null)
                {
                    Debug.LogError($"Searching for package {id} failed");
                    return;
                }

                PackageInfo packageInfo = request.Result[0];
                string packageName = packageInfo.name;
                
                //Installed in project?
                bool installed = packageInfo.resolvedPath != string.Empty;

                if (installed)
                {
                    Debug.Log($"{packageName} is already installed");
                    return;
                }
                
                Debug.Log($"Installation of package \"{packageName}\" will start in a moment...");
                AddRequest addRequest = Client.Add(packageInfo.name + "@" + packageInfo.versions.latestCompatible);
                
            }
        }
    }
}
