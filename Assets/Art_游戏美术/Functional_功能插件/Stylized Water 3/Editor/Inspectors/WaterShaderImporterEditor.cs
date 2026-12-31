// Stylized Water 3 by Staggart Creations (http://staggart.xyz)
// COPYRIGHT PROTECTED UNDER THE UNITY ASSET STORE EULA (https://unity.com/legal/as-terms)
//    • Copying or referencing source code for the production of new asset store, or public, content is strictly prohibited!
//    • Uploading this file to a public repository will subject it to an automated DMCA takedown request.

using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEditor.AssetImporters;

namespace StylizedWater3
{
    [CustomEditor(typeof(WaterShaderImporter))]
    [CanEditMultipleObjects]
    public class WaterShaderImporterEditor : ScriptedImporterEditor
    {
        private WaterShaderImporter importer;

        private SerializedProperty template;

        private SerializedProperty settings;

        private SerializedProperty shaderName;
        private SerializedProperty hidden;
        private SerializedProperty type;

        private SerializedProperty forceSimpleShadingOnHardware;
        private SerializedProperty autoIntegration;
        private SerializedProperty fogIntegration;
        private SerializedProperty renderingIntegration;

        private SerializedProperty lightCookies;
        private SerializedProperty additionalLightCaustics;
        private SerializedProperty additionalLightTranslucency;
        private SerializedProperty singleCausticsLayers;

        private SerializedProperty customIncludeDirectives;
        private SerializedProperty additionalPasses;
        
        private SerializedProperty configurationState;

        private bool underwaterRenderingInstalled;
        private bool dynamicEffectsInstalled;
        private bool riverModelerInstalled;
        private Integrations.Integration<Integrations.FogAssets> firstFogIntegration;
        private Integrations.Integration<Integrations.RenderingAssets> firstRenderingIntegration;
        private bool curvedWorldInstalled;

        private bool showDependencies;

        private ShaderData shaderData;
        
        public override void OnEnable()
        {
            base.OnEnable();

            underwaterRenderingInstalled = StylizedWaterEditor.UnderwaterRenderingInstalled();
            dynamicEffectsInstalled = StylizedWaterEditor.DynamicEffectsInstalled();
            riverModelerInstalled = StylizedWaterEditor.RiverModelerInstalled();
            firstFogIntegration = Integrations.GetFirstInstalledFogAsset();
            firstRenderingIntegration = Integrations.GetFirstInstalledRenderingAsset();
            curvedWorldInstalled = StylizedWaterEditor.CurvedWorldInstalled(out var _);

            importer = (WaterShaderImporter)target;

            template = serializedObject.FindProperty("template");

            settings = serializedObject.FindProperty("settings");
            //settings.isExpanded = true;

            shaderName = settings.FindPropertyRelative("shaderName");
            hidden = settings.FindPropertyRelative("hidden");
            type = settings.FindPropertyRelative("type");
            
            forceSimpleShadingOnHardware = settings.FindPropertyRelative("forceSimpleShadingOnHardware");
            lightCookies = settings.FindPropertyRelative("lightCookies");
            additionalLightCaustics = settings.FindPropertyRelative("additionalLightCaustics");
            additionalLightTranslucency = settings.FindPropertyRelative("additionalLightTranslucency");
            singleCausticsLayers = settings.FindPropertyRelative("singleCausticsLayer");

            autoIntegration = settings.FindPropertyRelative("autoIntegration");
            fogIntegration = settings.FindPropertyRelative("fogIntegration");
            renderingIntegration = settings.FindPropertyRelative("renderingIntegration");

            customIncludeDirectives = settings.FindPropertyRelative("customIncludeDirectives");
            additionalPasses = settings.FindPropertyRelative("additionalPasses");
            
            configurationState = serializedObject.FindProperty("configurationState");

            Shader shader = importer.GetShader();
            if (shader != null)
            {
                shaderData = ShaderUtil.GetShaderData(shader);
            }
        }

        public override bool HasPreviewGUI()
        {
            //Hide the useless sphere preview :)
            return false;
        }

        public override void OnInspectorGUI()
        {
            //base.OnInspectorGUI();
            Color defaultColor = GUI.contentColor;

            UI.DrawHeader();

            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(importer.assetPath);
            if (shader == null)
            {
                UI.DrawNotification("着色器编译失败，请尝试手动重新编译。", MessageType.Error);
            }

            UI.DrawNotification(EditorSettings.asyncShaderCompilation == false, "编辑器设置中禁用了异步着色器编译。" +
                                                                                "\n\n" +
                                                                                "尝试编译此着色器时很可能造成编辑器崩溃（D3D11 Swapchain 错误）。", "启用", () =>
            {
                EditorSettings.asyncShaderCompilation = true;
            }, MessageType.Error);
            
            if (GUILayout.Button(new GUIContent("  重新编译", EditorGUIUtility.IconContent("RotateTool").image), GUILayout.MinHeight(30f)))
            {
                importer.Reimport();
                return;
            }

            GUILayout.Space(-2f);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledGroupScope(shader == null))
                {
                    if (GUILayout.Button(new GUIContent("  查看生成的代码", EditorGUIUtility.IconContent("align_horizontally_left_active").image), EditorStyles.miniButtonLeft, GUILayout.Height(28f)))
                    {
                        GenericMenu menu = new GenericMenu();

                        menu.AddItem(new GUIContent("启用曲面细分"), false, () => OpenGeneratedCode(true));
                        menu.AddItem(new GUIContent("不启用曲面细分"), false, () => OpenGeneratedCode(false));

                        menu.ShowAsContext();
                    }
                    if (GUILayout.Button(new GUIContent("清除缓存", "Unity 着色器编译器会缓存已编译的着色器并在内部使用。" +
                                                                       "\n\n这可能产生误报，如在 URP 着色器库导入前先导入此着色器。" +
                                                                       "\n\n清除缓存可触发重新编译，使着色器正确反映当前项目及依赖项状态。"), EditorStyles.miniButtonRight, GUILayout.Height(28f)))
                    {
                        importer.ClearCache();
                    }
                }
            }

            EditorGUILayout.Space();

            serializedObject.Update();
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.PropertyField(template, new GUIContent("模板", template.tooltip));

            if (template.objectReferenceValue == null) EditorGUILayout.HelpBox("• 默认认为模板位于此文件自身内容中", MessageType.None);
            //EditorGUILayout.LabelField(importer.GetTemplatePath(), EditorStyles.miniLabel);

            EditorGUILayout.Space();

            EditorGUILayout.LabelField("设置", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(shaderName, new GUIContent("着色器名称", shaderName.tooltip));
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(hidden, new GUIContent("隐藏", hidden.tooltip));
            EditorGUI.indentLevel--;

            EditorGUILayout.PropertyField(type, new GUIContent("类型", type.tooltip));
            
            EditorGUILayout.Separator();
            
            EditorGUILayout.LabelField("覆盖设置", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(forceSimpleShadingOnHardware, new GUIContent("强制简单着色", forceSimpleShadingOnHardware.tooltip));

            if (type.intValue == (int)WaterShaderImporter.WaterShaderSettings.ShaderType.WaterSurface)
            {
                EditorGUILayout.Space();

                EditorGUILayout.LabelField("兼容集成", EditorStyles.boldLabel);

                EditorGUILayout.PropertyField(autoIntegration, new GUIContent("自动检测", autoIntegration.tooltip));
                if (autoIntegration.boolValue)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUI.indentLevel++;
                        EditorGUILayout.LabelField("雾效后处理", GUILayout.MaxWidth(EditorGUIUtility.labelWidth));
                        EditorGUI.indentLevel--;

                        using (new EditorGUILayout.HorizontalScope(EditorStyles.textField))
                        {
                            GUI.contentColor = Color.green;
                            EditorGUILayout.LabelField(firstFogIntegration.name);

                            GUI.contentColor = defaultColor;
                        }
                    }
                    
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUI.indentLevel++;
                        EditorGUILayout.LabelField("渲染", GUILayout.MaxWidth(EditorGUIUtility.labelWidth));
                        EditorGUI.indentLevel--;

                        using (new EditorGUILayout.HorizontalScope(EditorStyles.textField))
                        {
                            GUI.contentColor = Color.green;
                            EditorGUILayout.LabelField(firstRenderingIntegration.name);

                            GUI.contentColor = defaultColor;
                        }
                    }
                }
                else
                {
                    EditorGUILayout.PropertyField(fogIntegration, new GUIContent("雾效集成", fogIntegration.tooltip));
                    EditorGUILayout.PropertyField(renderingIntegration, new GUIContent("渲染集成", renderingIntegration.tooltip));
                }
                if (curvedWorldInstalled)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField("Curved World 2020", GUILayout.MaxWidth(EditorGUIUtility.labelWidth));

                        using (new EditorGUILayout.HorizontalScope(EditorStyles.textField))
                        {
                            GUI.contentColor = Color.green;
                            EditorGUILayout.LabelField("已安装");
                            GUI.contentColor = defaultColor;
                        }
                    }
                    
                    EditorGUILayout.HelpBox("Curved World 集成需要少量手动修改代码，请参阅文档。", MessageType.Info);
                }
                
                #if META_XR_SDK
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Meta XR", GUILayout.MaxWidth(EditorGUIUtility.labelWidth));
                    using (new EditorGUILayout.HorizontalScope(EditorStyles.textField))
                    {
                        GUI.contentColor = Color.green;
                        EditorGUILayout.LabelField("已安装");
                        GUI.contentColor = defaultColor;
                    }
                }
                
                EditorGUILayout.HelpBox("使用 Meta 深度着色器 API 应用环境遮挡。", MessageType.Info);
                
                #endif
                
                EditorGUILayout.Space();

                EditorGUILayout.LabelField("功能支持", EditorStyles.boldLabel);

                EditorGUILayout.PropertyField(lightCookies, new GUIContent("灯光遮罩", lightCookies.tooltip));
                EditorGUILayout.PropertyField(additionalLightCaustics, new GUIContent("附加灯光焦散", additionalLightCaustics.tooltip));
                EditorGUILayout.PropertyField(additionalLightTranslucency, new GUIContent("附加灯光散射", additionalLightTranslucency.tooltip));
                EditorGUILayout.PropertyField(singleCausticsLayers, new GUIContent("单层焦散", singleCausticsLayers.tooltip));
            }

            EditorGUILayout.Space();

            EditorGUILayout.LabelField("扩展功能", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("水下渲染", GUILayout.MaxWidth(EditorGUIUtility.labelWidth));

                using (new EditorGUILayout.HorizontalScope(EditorStyles.textField))
                {
                    if (underwaterRenderingInstalled)
                    {
                        GUI.contentColor = Color.green;
                        EditorGUILayout.LabelField("已安装");
                    }
                    else
                    {
                        GUI.contentColor = new Color(1f, 0.65f, 0f);
                        EditorGUILayout.LabelField("（未安装）");
                    }

                    GUI.contentColor = defaultColor;
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("动态效果", GUILayout.MaxWidth(EditorGUIUtility.labelWidth));

                using (new EditorGUILayout.HorizontalScope(EditorStyles.textField))
                {
                    if (dynamicEffectsInstalled)
                    {
                        GUI.contentColor = Color.green;
                        EditorGUILayout.LabelField("已安装");
                    }
                    else
                    {
                        GUI.contentColor = new Color(1f, 0.65f, 0f);
                        EditorGUILayout.LabelField("（未安装）");
                    }

                    GUI.contentColor = defaultColor;
                }
            }
            
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("河流建模器", GUILayout.MaxWidth(EditorGUIUtility.labelWidth));

                using (new EditorGUILayout.HorizontalScope(EditorStyles.textField))
                {
                    if (riverModelerInstalled)
                    {
                        GUI.contentColor = Color.green;
                        EditorGUILayout.LabelField("已安装");
                    }
                    else
                    {
                        GUI.contentColor = new Color(1f, 0.65f, 0f);
                        EditorGUILayout.LabelField("（未安装）");
                    }

                    GUI.contentColor = defaultColor;
                }
            }

            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(customIncludeDirectives, new GUIContent("自定义 Include 指令", customIncludeDirectives.tooltip));
            if (customIncludeDirectives.isExpanded)
            {
                EditorGUILayout.HelpBox("这些指令定义在 HLSLINCLUDE 块中，适用于所有渲染通道。" +
                                        "\nMay be used to insert custom code.", MessageType.Info);
            }
            EditorGUILayout.PropertyField(additionalPasses, new GUIContent("附加渲染通道", additionalPasses.tooltip));
            if (additionalPasses.isExpanded)
            {
                EditorGUILayout.LabelField("已编译的通道：", EditorStyles.miniBoldLabel);
                if (shaderData != null)
                {
                    ShaderData.Subshader subShader = shaderData.GetSubshader(0);
                    int passCount = subShader.PassCount;
                    for (int i = 0; i < passCount; i++)
                    {
                        EditorGUILayout.LabelField($"{i}: {subShader.GetPass(i).Name}", EditorStyles.miniLabel);
                    }
                }
            }

            if (EditorGUI.EndChangeCheck())
            {
                //Force the parameter to a matching value.
                //This way, if the "auto-integration" option is used, the .meta file will be changed when using the shader in a package, spanning different projects.
                //When switching a different project, the file will be seen as changed and will be re-imported, in turn applying the project-specific integration.
                if (autoIntegration.boolValue)
                {
                    fogIntegration.intValue = (int)firstFogIntegration.asset;
                    renderingIntegration.intValue = (int)firstRenderingIntegration.asset;
                }

                serializedObject.ApplyModifiedProperties();
            }

            this.ApplyRevertGUI();

            showDependencies = EditorGUILayout.BeginFoldoutHeaderGroup(showDependencies, $"依赖项（{importer.dependencies.Count}）");

            if (showDependencies)
            {
                this.Repaint();

                using (new EditorGUILayout.VerticalScope(EditorStyles.textArea))
                {
                    foreach (string dependency in importer.dependencies)
                    {
                        var rect = EditorGUILayout.BeginHorizontal(EditorStyles.miniLabel);

                        if (rect.Contains(Event.current.mousePosition))
                        {
                            EditorGUIUtility.AddCursorRect(new Rect(Event.current.mousePosition.x, Event.current.mousePosition.y, 27, 27), MouseCursor.Link);
                            EditorGUI.DrawRect(rect, Color.gray * (EditorGUIUtility.isProSkin ? 0.66f : 0.20f));
                        }

                        if (GUILayout.Button(dependency == string.Empty ? new GUIContent(" （缺失）", EditorGUIUtility.IconContent("console.warnicon.sml").image) : new GUIContent(" " + dependency, EditorGUIUtility.IconContent("TextAsset Icon").image),
                                EditorStyles.miniLabel, GUILayout.Height(20f)))
                        {
                            if (dependency != string.Empty)
                            {
                                TextAsset file = AssetDatabase.LoadAssetAtPath<TextAsset>(dependency);

                                EditorGUIUtility.PingObject(file);
                            }
                        }
                        EditorGUILayout.EndHorizontal();
                    }
                }

                EditorGUILayout.HelpBox("修改、移动或删除这些文件会触发着色器重新导入。", MessageType.Info);
            }
            EditorGUILayout.EndFoldoutHeaderGroup();

            //EditorGUILayout.PropertyField(configurationState);
            
            UI.DrawFooter();

            if (shader)
            {
                UI.DrawNotification(ShaderUtil.ShaderHasError(shader), "缓存可能导致误报。", "清除缓存", () => importer.ClearCache(true), MessageType.Warning);
            }
        }

        void OpenGeneratedCode(bool tessellation)
        {
            importer = (WaterShaderImporter)target;

            string folder = $"{Application.dataPath.Replace("Assets", string.Empty)}Temp/";
            if(Directory.Exists(folder) == false) Directory.CreateDirectory(folder);
            
            string templatePath = importer.GetTemplatePath();
            string[] lines = File.ReadAllLines(templatePath);
            
            string code = TemplateParser.CreateShaderCode(importer.GetTemplatePath(), ref lines, importer, tessellation);
            
            string filePath = $"{folder}{importer.settings.shaderName}(Generated Code).shader";
            File.WriteAllText(filePath, code);

            if (!File.Exists(filePath))
            {
                Debug.LogError(string.Format("Path {0} doesn't exists", filePath));
                return;
            }

            string externalScriptEditor = ScriptEditorUtility.GetExternalScriptEditor();
            if (externalScriptEditor != "internal")
            {
                InternalEditorUtility.OpenFileAtLineExternal(filePath, 0);
            }
            else
            {
                Application.OpenURL("file://" + filePath);
            }
        }
    }
}