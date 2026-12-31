using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UPM = UnityEditor.PackageManager;
using Controller = Gafa.CozyDualColor.CozyDualColor;

namespace Gafa.CozyDualColor.Editor
{
    internal sealed class DualColorWindow : EditorWindow
    {
        const string Title = "受光与阴影色彩 V12.4";
        const string ControlName = "COZY · 受光与阴影色彩";
        const string PackageRoot = "Packages/" + DualPatch.Package + "/";
        const string HeaderId = "569c76ce91fd42ea97a44ecbd613df79";

        [SerializeField] bool withGrass = true;
        [SerializeField] bool details;
        DualFiles files;
        bool installed, resolved, hasGrass;
        string status = "", report = "";
        string[] skips = Array.Empty<string>();
        Vector2 scroll;
        Controller current;
        UnityEditor.Editor controls;
        Scene observedScene;

        [MenuItem("Tools/COZY/受光与阴影色彩")]
        public static void Open()
        {
            var w=GetWindow<DualColorWindow>();
            w.titleContent=new GUIContent(Title);
            w.minSize=new Vector2(355,355);
            w.ReadState();
        }

        bool refreshed;
        string diagnosis="";
        bool matchesPath;
        static UPM.PackageInfo PackageInfo()
        {
            var p=UPM.PackageInfo.FindForAssetPath(PackageRoot+"ShaderLibrary/Lighting.hlsl");
            if(p!=null && p.name==DualPatch.Package && !string.IsNullOrEmpty(p.resolvedPath))return p;
            p=UPM.PackageInfo.FindForAssetPath(PackageRoot+"package.json");
            if(p!=null && p.name==DualPatch.Package && !string.IsNullOrEmpty(p.resolvedPath))return p;
            return UPM.PackageInfo.GetAllRegisteredPackages().FirstOrDefault(x=>x.name==DualPatch.Package);
        }
        static string ComparisonPath(string path)=>Path.GetFullPath(path).Replace((char)92,'/').TrimEnd('/');
        void ShowReason()
        {
            status=diagnosis;
            Debug.LogWarning(Title+"\n"+diagnosis);
            EditorUtility.DisplayDialog(Title,diagnosis,"知道了");
        }
        bool? approvedDirtyShaders;
        bool Writable(string path)
        {
            string label=Path.GetFileName(path);
            if((File.GetAttributes(path)&FileAttributes.ReadOnly)!=0)
                throw new IOException(label+"：磁盘只读，未修改。请确认文件属性或签出状态。");
            if(!AssetDatabase.IsOpenForEdit(path,StatusQueryOptions.ForceUpdate))
                throw new IOException(label+"：Unity 或版本控制未允许编辑，请检查签出状态。");
            var obj=AssetDatabase.LoadMainAssetAtPath(path);
            var importer=AssetImporter.GetAtPath(path);
            if(importer && EditorUtility.IsDirty(importer))
                throw new IOException(label+"：导入设置尚未应用，请先在检查器中应用或撤销。");
            if(!obj || !EditorUtility.IsDirty(obj))return true;
            string role=null;
            foreach(string key in new[]{"leaf","imp","poly"})
                if(AssetDatabase.GUIDToAssetPath(DualFiles.Spec(key).id)==path)role=key;
            if(role==null || !(obj is Shader) || !DualFiles.KnownShaderSource(role,File.ReadAllBytes(path)))
                throw new IOException(label+"：资源未保存或源码版本不匹配，未覆盖。");
            if(!approvedDirtyShaders.HasValue)
                approvedDirtyShaders=EditorUtility.DisplayDialog(Title,"Unity 标记着色器对象已修改。本次仅允许通过源码校验的 BK 树叶、远景替身和 Polytope 植被按磁盘文件处理。重新导入可能丢失未保存的编辑。请确认外部改动已保存。","按磁盘源码继续","跳过未保存项");
            if(!approvedDirtyShaders.Value)throw new IOException(label+"：已跳过未保存项。");
            return true;
        }

        void OnEnable()
        {
            titleContent=new GUIContent(Title);
            minSize=new Vector2(355,355);
            EditorApplication.delayCall+=ReadState;
        }
        void OnDisable()
        {
            EditorApplication.delayCall-=ReadState;
            if(controls) DestroyImmediate(controls);
        }
        void OnFocus() => ReadState();
        void OnInspectorUpdate() { if(current) Repaint(); }
        void OnHierarchyChange() { if(!current || observedScene!=SceneManager.GetActiveScene()) Locate(); Repaint(); }
        void OnProjectChange() => ReadState();

        static Controller[] Controllers()
        {
            Scene s=SceneManager.GetActiveScene();
            if(!s.IsValid() || !s.isLoaded) return Array.Empty<Controller>();
            return s.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<Controller>(true)).ToArray();
        }
        void Locate()
        {
            observedScene=SceneManager.GetActiveScene();
            current=Controllers().FirstOrDefault();
        }
        void ReadState()
        {
            if(!this) return;
            resolved=matchesPath=installed=false;
            try
            {
                files=new DualFiles(Directory.GetParent(Application.dataPath).FullName,
                    id=>AssetDatabase.GUIDToAssetPath(id),Writable);
                installed=files.HasCode;
                var pkg=PackageInfo();
                string actual=pkg==null ? "" : pkg.resolvedPath;
                bool same=!string.IsNullOrEmpty(actual) && string.Equals(ComparisonPath(actual),ComparisonPath(files.embedded),StringComparison.OrdinalIgnoreCase);
                matchesPath=same && pkg.version=="17.3.0" && (pkg.source==UPM.PackageSource.Embedded || pkg.source==UPM.PackageSource.Local);
                resolved=installed && matchesPath;
                string reason=pkg==null ? "Unity 未返回 URP 包信息。" :
                    !same ? "Unity 实际加载路径与工程内嵌目录不同。" :
                    !matchesPath ? "URP 版本或包来源不匹配。" :
                    !files.ExistsLighting ? "工程内没有 Lighting.hlsl。" :
                    !installed && files.HasState ? "检测到安装记录，但光照文件中缺少适配标记。" :
                    !installed ? "尚未安装基础光照。" :
                    !files.IsCurrent ? "光照代码版本较旧。" :
                    !files.HasState ? "缺少本机备份记录。" : "URP 已就绪。";
                diagnosis=reason+"\n实际："+(pkg==null?"未识别":pkg.version+" / "+pkg.source+" / "+actual)+
                    "\n预期："+files.embedded+"\n光照标记："+(installed?"有":"无")+"，备份目录："+(files.HasState?"有":"无");
                hasGrass=installed && files.HasGrass;
                skips=files.Skipped();
                Locate();
            }
            catch(Exception e) { resolved=matchesPath=false; diagnosis=status=e.Message; }
            Repaint();
        }

        static void SceneGuard()
        {
            Scene s=SceneManager.GetActiveScene();
            if(!s.IsValid() || !s.isLoaded || EditorSceneManager.IsPreviewScene(s) ||
                PrefabStageUtility.GetCurrentPrefabStage()!=null)
                throw new InvalidOperationException("请退出预制体模式，打开要调色的场景。");
            if(Controllers().Length>1)
                throw new InvalidOperationException("当前场景有多个色彩控制器，请只保留一个。");
        }
        void Add()
        {
            SceneGuard();
            Locate();
            if(!current)
            {
                var owner=new GameObject(ControlName);
                Undo.RegisterCreatedObjectUndo(owner,"添加色彩控制器");
                current=Undo.AddComponent<Controller>(owner);
                current.lightGrass=files.HasGrass;
                current.createdByInstaller=true;
                EditorUtility.SetDirty(current);
                EditorSceneManager.MarkSceneDirty(owner.scene);
            }
            current.Apply();
            Selection.activeGameObject=current.gameObject;
            SceneView.RepaintAll();
        }
        DualFiles.Plan Prepare()
        {
            var info=PackageInfo();
            if(info==null || info.name!=DualPatch.Package ||
                (info.source!=UPM.PackageSource.Registry && info.source!=UPM.PackageSource.BuiltIn && info.source!=UPM.PackageSource.Embedded && !matchesPath))
                throw new InvalidOperationException("找不到内置、注册表或项目内嵌的 URP 17.3.0。不会修改共享软件包。");
            string path=AssetDatabase.GUIDToAssetPath(HeaderId);
            if(string.IsNullOrEmpty(path))
                path=(Path.GetDirectoryName(AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(this))) +
                    "/DualColor.hlsl.txt").Replace('\\','/');
            if(!File.Exists(path)) throw new FileNotFoundException("请完整复制 COZY_DualColor 文件夹及其 .meta 文件。");
            string config=null;
            if(!matchesPath)
            {
                var cfg=UPM.PackageInfo.FindForAssetPath("Packages/"+DualPatch.Package+"-config/Runtime/ShaderConfig.cs.hlsl");
                if(cfg==null || cfg.name!=DualPatch.Package+"-config")
                    throw new InvalidOperationException("没有找到工程正在使用的 URP 配置包。");
                if(cfg.source==UPM.PackageSource.Registry || cfg.source==UPM.PackageSource.BuiltIn)
                    config=cfg.resolvedPath;
                // Keep separately managed local and embedded configuration packages as-is.
            }
            Debug.Log("[COZY Dual Color] URP preflight: project="+Directory.GetParent(Application.dataPath).FullName+
                "; source="+info.source+"; version="+info.version+"; resolvedPath="+info.resolvedPath+
                "; target="+Path.GetFullPath(Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Packages/"+DualPatch.Package))+
                "; targetExists="+Directory.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Packages/"+DualPatch.Package)));
            return files.Inspect(info.resolvedPath,info.version,!matchesPath,
                withGrass,DualPatch.Decode(File.ReadAllBytes(path)),config);
        }
        void Install()
        {
            SceneGuard();
            var plan=Prepare();
            var scene=SceneManager.GetActiveScene();
            string text="当前场景为「"+scene.name+"」。\n\n"+
                (plan.newPackage ? "会把本机 URP 17.3.0"+(plan.configPath!=null?" 和配置包":"")+"复制到工程的 Packages，更新前需要先还原。" :
                   "会备份并调整工程现有内嵌 URP 的 Lighting.hlsl。")+
                "\n匹配了 "+plan.Extras+" 份自定义着色器文件。"+
                (plan.Grass ? "Grass01 将改用专用着色器，原材质文件会备份。" : "保留原 Grass01。")+
                "\n备份位于工程根目录 CozyDual_Backups。场景需手动保存。"+
                (plan.skipped.Count>0 ? "\n\n以下项目会跳过\n"+string.Join("\n",plan.skipped) : "");
            if(!EditorUtility.DisplayDialog("安装前检查",text,"安装并添加控制器","取消"))return;
            if (scene!=SceneManager.GetActiveScene())
                throw new InvalidOperationException("活动场景已切换，请重新安装。");
            bool done=false;
            try
            {
                EditorUtility.DisplayProgressBar(Title,"正在备份、写入并校验光照代码…",0.45f);
                files.Install(plan);
                done=true;
                Add();
                SessionState.SetBool(Pending,true);
                EditorApplication.delayCall+=ContinueV12;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if(done) RefreshPackage(plan.newPackage || !resolved);
            }
            status="已写入。等待 Unity 导入完成，使用 Ctrl+S 保存当前场景。";
        }
        void Restore(bool upgrading = false)
        {
            if(PrefabStageUtility.GetCurrentPrefabStage()!=null)
                throw new InvalidOperationException("请退出预制体模式，再还原工程。");
            if(!EditorUtility.DisplayDialog("还原适配",
                (upgrading ? "先还原旧版光照代码。Grass01 只还原 Shader 引用，保留现有材质参数，并保留场景控制器及滑杆数值。还原后请一键安装 V12.4。" : "校验原始备份并还原整个工程的光照代码。Grass01 只还原 Shader 引用，保留现有材质参数。工具创建的独立控制器会从当前场景移除，其他场景的控制器需单独移除。") + "\n\n检测到其他源文件后续编辑时将停止还原。",
                "还原","取消")) return;
            bool changed=false;
            bool wasCopy=files.CopiedPackage;
            try
            {
                EditorUtility.DisplayProgressBar(Title,"正在核对备份并还原…",0.55f);
                if(upgrading) withGrass=files.HasGrass;
                SessionState.SetBool(Pending,false);
                if(FlatKitBridge.CanRestore)FlatKitBridge.Run(true);
                files.CompleteExtras(true);
                if(files.BkActive) files.SyncBk(true);
                string saved=files.Restore();
                changed=true;
                Debug.Log("COZY 色彩原文件已还原。归档位置为 "+saved);
                if(!upgrading) foreach(var controller in Controllers())
                {
                    GameObject go=controller.gameObject;
                    if(controller.createdByInstaller && go.name==ControlName && go.transform.parent==null && go.transform.childCount==0 &&
                        go.GetComponents<Component>().Length==2 && !PrefabUtility.IsPartOfPrefabInstance(go))
                        Undo.DestroyObjectImmediate(go);
                    else
                    {
                        Undo.RecordObject(controller,"关闭色彩控制器");
                        controller.enabled=false;
                        EditorUtility.SetDirty(controller);
                    }
                }
                report="";
                status=upgrading ? "已还原旧版。等待 Unity 导入完成后，请一键安装 V12.4。" : "已还原。请保存场景，等 Unity 重新导入完成。";
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if(changed) RefreshPackage(wasCopy);
            }
        }
        static void RefreshPackage(bool resolve)
        {
            SceneView.RepaintAll();
            if(resolve) UPM.Client.Resolve();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        }

        void ValidateShaders()
        {
            int count=0;
            var issues=new List<string>();
            foreach(string id in CheckList.Shaders)
            {
                var path=AssetDatabase.GUIDToAssetPath(id);
                var shader=string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Shader>(path);
                if(!shader) { issues.Add("缺少 "+ (path==""?id:path)); continue; }
                count++;
                if(ShaderUtil.ShaderHasError(shader))issues.Add("编译报错  "+shader.name);
            }
            if(hasGrass)
            {
                var path=AssetDatabase.GUIDToAssetPath(DualFiles.Spec("grass").id);
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat || !mat.shader || mat.shader.name!="GAFA/COZY/Grass01 Dual Color")
                    issues.Add("Grass01 引用尚未就绪");
                else if(ShaderUtil.ShaderHasError(mat.shader)) issues.Add("Grass01 着色器报错");
                else count++;
            }
            report="已读取 "+count+" 个着色器的当前编译记录。"+
                (issues.Count==0 ? "未发现已上报的错误，未强制编译所有变体。" : "\n"+string.Join("\n",issues));
            if(issues.Count>0)Debug.LogWarning(report);
        }
        static string Pending=>"CozyV12.pending."+Application.dataPath;
        [InitializeOnLoadMethod]
        static void ResumeV12()
        {
            if(SessionState.GetBool(Pending,false))EditorApplication.delayCall+=ContinueV12;
        }
        static void ContinueV12()
        {
            if(!SessionState.GetBool(Pending,false))return;
            if(EditorApplication.isCompiling || EditorApplication.isUpdating)
            {EditorApplication.delayCall+=ContinueV12;return;}
            SessionState.SetBool(Pending,false);
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var w=GetWindow<DualColorWindow>();
            w.ReadState();
            if(!w.resolved || !w.current || !w.files.IsCurrent)
            {w.status="基础安装已写入。请等 URP 加载后再次点击一键适配。";return;}
            try{w.ApplyAll();}catch(Exception e){w.status=e.Message;Debug.LogException(e);}
        }
        void ApplyAll()
        {
            approvedDirtyShaders=null;
            SceneGuard();
            if(!files.HasState)throw new InvalidOperationException("缺少本机基础备份，请在原安装工程操作。");
            if(!resolved || !files.IsCurrent)throw new InvalidOperationException("请等待当前工程加载基础受光适配。");
            if(!current)Add();
            if(!current.isActiveAndEnabled)throw new InvalidOperationException("请先启用当前场景的色彩控制器。");
            var lines=new List<string>();
            try { lines.Add(files.SyncBk(false)); }
            catch(Exception ex){lines.Add("BK 未完成："+ex.Message);}
            try { FlatKitBridge.Run(false);lines.Add("FlatKit 已接入。"); }
            catch(Exception ex){lines.Add("FlatKit 未完成："+ex.Message);}
            try { lines.Add(files.CompleteExtras(false)); }
            catch(Exception ex){lines.Add("附加光照未完成："+ex.Message);}
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            if(current)
            {
                if(!current.syncFlatKit)
                {
                    Undo.RecordObject(current,"统一 FlatKit 受光");
                    current.syncFlatKit=true;
                    EditorUtility.SetDirty(current);
                    EditorSceneManager.MarkSceneDirty(current.gameObject.scene);
                }
                current.FindWater();
                current.Apply();
                lines.Add("水面排除槽位："+current.WaterCount+"（正式场景预计 2）。");
            }
            try{AuditPaths(lines);ValidateShaders();}
            catch(Exception ex){lines.Add("检查未完成："+ex.Message);}
            refreshed=true;
            status=string.Join("\n",lines);
            Debug.Log(status);
            SceneView.RepaintAll();
        }
        void AuditPaths(List<string> result)
        {
            var issues=new List<string>();
            int count=0;
            foreach(string id in CheckList.Shaders)
            {
                string path=AssetDatabase.GUIDToAssetPath(id);
                if(string.IsNullOrEmpty(path))continue;
                string name=Path.GetFileName(path);
                if(!name.StartsWith("SyntyStudios_"))continue;
                string src=File.ReadAllText(path);
                if(src.Contains("UniversalFragmentPBR(") || src.Contains("UniversalFragmentBlinnPhong("))
                    count++;
                else issues.Add(name);
            }
            result.Add("Synty 使用 URP 前向入口："+count+"/4。");
            var found=new HashSet<string>();
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            foreach(var m in r.sharedMaterials)
            {
                if(!m || !m.shader)continue;
                var path=AssetDatabase.GetAssetPath(m.shader);
                if(!path.EndsWith(".shadergraph",StringComparison.OrdinalIgnoreCase)||!found.Add(path))continue;
                var file=path;
                if(path.StartsWith("Packages/"))
                {
                    var pkg=UPM.PackageInfo.FindForAssetPath(path);
                    if(pkg!=null)file=Path.Combine(pkg.resolvedPath,path.Substring(("Packages/"+pkg.name+"/").Length));
                }
                if(!File.Exists(file)){issues.Add(m.shader.name);continue;}
                var graph=File.ReadAllText(file);
                if(graph.Contains("UniversalLitSubTarget")&&!graph.Contains("UniversalUnlitSubTarget"))
                    result.Add(m.shader.name+"：检测到 URP Lit 目标。");
                else issues.Add(m.shader.name);
            }
            if(issues.Count>0)result.Add("仍需核实光照路径："+string.Join("、",issues));
        }
        void Execute(Action action)
        {
            approvedDirtyShaders=null;
            status="";
            try { action(); }
            catch(Exception e)
            {
                status=e.Message;
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title,status,"知道了");
            }
            finally { ReadState(); }
            GUIUtility.ExitGUI();
        }
        internal static void DrawEntry(DualColorWindow host)
        {
            EditorGUILayout.LabelField(Title,EditorStyles.boldLabel);
            bool busy=EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating;
            using(new EditorGUI.DisabledScope(busy))
            {
                if(GUILayout.Button("一键适配全部光照（排除水面）",GUILayout.Height(33)))
                {
                    var w=host ? host : GetWindow<DualColorWindow>();
                    w.scroll=Vector2.zero;
                    w.Focus();
                    w.Execute(w.StartAdaptation);
                }
            }
            if(busy)EditorGUILayout.HelpBox("退出运行模式并等待编译和导入完成后即可操作。",MessageType.Info);
        }
        void StartAdaptation()
        {
            ReadState();
            if(files==null)throw new InvalidOperationException("读取工程设置失败，请检查控制台。");
            if(!installed && !files.HasState)
            {
                if(Directory.Exists(files.embedded) && !matchesPath){ShowReason();return;}
                Install();return;
            }
            if(!matchesPath){ShowReason();return;}
            if(!installed && files.HasState)
            {
                string path=AssetDatabase.GUIDToAssetPath(HeaderId);
                if(string.IsNullOrEmpty(path)||!File.Exists(path)){diagnosis+="\n缺少 DualColor.hlsl.txt，未写入。";ShowReason();return;}
                string header=DualPatch.Decode(File.ReadAllBytes(path));
                try
                {
                    string desc=files.RestoreLightingOnly(header,false);
                    if(!EditorUtility.DisplayDialog(Title,desc+"\n仅恢复上次安装的 Lighting.hlsl，继续吗？","修复并继续","取消"))return;
                    files.RestoreLightingOnly(header,true);
                }
                catch(Exception e){diagnosis+="\n"+e.Message;ShowReason();return;}
                AssetDatabase.ImportAsset(PackageRoot+"ShaderLibrary/Lighting.hlsl",ImportAssetOptions.ForceUpdate);
                ReadState();
            }
            if(installed && !files.IsCurrent)
            {
                EditorUtility.DisplayDialog(Title,"检测到旧版，请先在下方还原旧版，再点击顶部适配。","知道了");
                return;
            }
            if(!installed || !resolved)
            {
                ShowReason();
                return;
            }
            ApplyAll();
        }
        void OnGUI()
        {
            DrawEntry(this);
            if(files==null) {EditorGUILayout.LabelField("读取工程设置中…");return;}
            if(observedScene!=SceneManager.GetActiveScene()) Locate();
            bool busy=EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating;
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.Space(9);

            EditorGUILayout.LabelField("当前场景   "+SceneManager.GetActiveScene().name,EditorStyles.miniLabel);
            EditorGUILayout.Space(6);
            if(!installed && !files.HasState)
            {
                EditorGUILayout.HelpBox("针对 URP 17.3.0 的前向渲染。工具会备份匹配的源码，使用工程内嵌 URP。原 COZY 天气和材质贴图保持不变。",MessageType.Info);
                withGrass=EditorGUILayout.ToggleLeft("让 Grass01 草片接收光照（可关闭）",withGrass);
            }
            else if(installed && !files.IsCurrent)
            {
                EditorGUILayout.HelpBox("检测到旧版光照代码。请先还原旧版，再一键安装 V12.4。你的场景材质无需重新替换。",MessageType.Warning);
                using(new EditorGUI.DisabledScope(busy || !files.HasState))
                    if(GUILayout.Button("还原旧版以便安装 V12.4",GUILayout.Height(33))) Execute(()=>Restore(true));
            }
            else if(!installed || !resolved)
            {
                EditorGUILayout.HelpBox(diagnosis,MessageType.Warning);
                if(GUILayout.Button("重新检查")) { ReadState(); GUIUtility.ExitGUI(); }
            }
            else
            {
                if(current)
                {
                    UnityEditor.Editor.CreateCachedEditor(current,typeof(DualColorInspector),ref controls);
                    if(controls is DualColorInspector inspector)inspector.DrawSettings();
                }
            }
            if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Info);
            if(!refreshed && skips.Length!=0) EditorGUILayout.HelpBox("历史记录（非当前结果，点击一键适配刷新）\n"+string.Join("\n",skips),MessageType.Warning);
            if(installed && !files.HasState)
                EditorGUILayout.HelpBox("当前工程没有本机备份记录。可调色，请在最初安装的工程还原。",MessageType.Warning);

            if(installed || files.HasState)
            {
                EditorGUILayout.Space(10);
                details=EditorGUILayout.Foldout(details,"检查结果与还原",true);
                if(details)
                {
                    using(new EditorGUI.DisabledScope(busy))
                    {
                        
                        if(!string.IsNullOrEmpty(report))EditorGUILayout.HelpBox(report,MessageType.Info);
                        if(files.HasState && GUILayout.Button("一键还原全部适配")) Execute(()=>Restore());
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
