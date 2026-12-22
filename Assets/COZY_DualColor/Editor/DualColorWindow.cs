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
        const string Title = "受光与阴影色彩 V9";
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

        static UPM.PackageInfo PackageInfo() =>
            UPM.PackageInfo.FindForAssetPath(PackageRoot + "ShaderLibrary/Lighting.hlsl");

        static bool Writable(string path)
        {
            if (!AssetDatabase.IsOpenForEdit(path, StatusQueryOptions.UseCachedIfPossible)) return false;
            UnityEngine.Object obj=AssetDatabase.LoadMainAssetAtPath(path);
            return !obj || !EditorUtility.IsDirty(obj);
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
            try
            {
                files=new DualFiles(Directory.GetParent(Application.dataPath).FullName,
                    id=>AssetDatabase.GUIDToAssetPath(id),Writable);
                installed=files.HasCode;
                var pkg=PackageInfo();
                resolved=installed && pkg!=null && pkg.source==UPM.PackageSource.Embedded &&
                    string.Equals(Path.GetFullPath(pkg.resolvedPath).TrimEnd('/','\\'),files.embedded,
                        StringComparison.OrdinalIgnoreCase);
                hasGrass=installed && files.HasGrass;
                skips=files.Skipped();
                Locate();
            }
            catch(Exception e) { status=e.Message; }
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
                (info.source!=UPM.PackageSource.Registry && info.source!=UPM.PackageSource.BuiltIn && info.source!=UPM.PackageSource.Embedded))
                throw new InvalidOperationException("找不到内置、注册表或项目内嵌的 URP 17.3.0。不会修改共享软件包。");
            string path=AssetDatabase.GUIDToAssetPath(HeaderId);
            if(string.IsNullOrEmpty(path))
                path=(Path.GetDirectoryName(AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(this))) +
                    "/DualColor.hlsl.txt").Replace('\\','/');
            if(!File.Exists(path)) throw new FileNotFoundException("请完整复制 COZY_DualColor 文件夹及其 .meta 文件。");
            string config=null;
            if(info.source!=UPM.PackageSource.Embedded)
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
            return files.Inspect(info.resolvedPath,info.version,info.source!=UPM.PackageSource.Embedded,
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
                (upgrading ? "先还原旧版光照代码。Grass01 只还原 Shader 引用，保留现有材质参数，并保留场景控制器及滑杆数值。还原后请一键安装 V9。" : "校验原始备份并还原整个工程的光照代码。Grass01 只还原 Shader 引用，保留现有材质参数。工具创建的独立控制器会从当前场景移除，其他场景的控制器需单独移除。") + "\n\n检测到其他源文件后续编辑时将停止还原。",
                "还原","取消")) return;
            bool changed=false;
            bool wasCopy=files.CopiedPackage;
            try
            {
                EditorUtility.DisplayProgressBar(Title,"正在核对备份并还原…",0.55f);
                if(upgrading) withGrass=files.HasGrass;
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
                status=upgrading ? "已还原旧版。等待 Unity 导入完成后，请一键安装 V9。" : "已还原。请保存场景，等 Unity 重新导入完成。";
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
        void Execute(Action action)
        {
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
        void OnGUI()
        {
            if(files==null) {EditorGUILayout.LabelField("读取工程设置中…");return;}
            if(observedScene!=SceneManager.GetActiveScene()) Locate();
            bool busy=EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating;
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.Space(9);
            EditorGUILayout.LabelField("COZY    /    受光与阴影色彩 V9",EditorStyles.boldLabel);
            EditorGUILayout.LabelField("当前场景   "+SceneManager.GetActiveScene().name,EditorStyles.miniLabel);
            EditorGUILayout.Space(6);
            if(!installed && !files.HasState)
            {
                EditorGUILayout.HelpBox("针对 URP 17.3.0 的前向渲染。工具会备份匹配的源码，使用工程内嵌 URP。原 COZY 天气和材质贴图保持不变。",MessageType.Info);
                withGrass=EditorGUILayout.ToggleLeft("让 Grass01 草片接收光照（可关闭）",withGrass);
                using(new EditorGUI.DisabledScope(busy))
                    if(GUILayout.Button("一键安装并添加控制器",GUILayout.Height(33))) Execute(Install);
            }
            else if(installed && !files.IsCurrent)
            {
                EditorGUILayout.HelpBox("检测到旧版光照代码。请先还原旧版，再一键安装 V9。你的场景材质无需重新替换。",MessageType.Warning);
                using(new EditorGUI.DisabledScope(busy || !files.HasState))
                    if(GUILayout.Button("还原旧版以便安装 V9",GUILayout.Height(33))) Execute(()=>Restore(true));
            }
            else if(!installed || !resolved)
            {
                EditorGUILayout.HelpBox("等待 Unity 重新加载 URP。若长时间未就绪，保存后重启工程或使用下方还原。",MessageType.Warning);
                if(GUILayout.Button("重新检查")) { ReadState(); GUIUtility.ExitGUI(); }
            }
            else if(!current)
            {
                using(new EditorGUI.DisabledScope(busy))
                    if(GUILayout.Button("添加到当前场景",GUILayout.Height(33))) Execute(Add);
            }
            else
            {
                UnityEditor.Editor.CreateCachedEditor(current,typeof(DualColorInspector),ref controls);
                if(controls) controls.OnInspectorGUI();
                if(GUILayout.Button("选中控制器")) Selection.activeGameObject=current.gameObject;
                if(!hasGrass) EditorGUILayout.LabelField("Grass01 保持原样。",EditorStyles.miniLabel);
            }
            if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Info);
            if(skips.Length!=0) EditorGUILayout.HelpBox("已跳过\n"+string.Join("\n",skips),MessageType.Warning);
            if(installed && !files.HasState)
                EditorGUILayout.HelpBox("当前工程没有本机备份记录。可调色，请在最初安装的工程还原。",MessageType.Warning);
            if(busy) EditorGUILayout.LabelField("安装或还原前请停止播放，并等 Unity 完成导入。",EditorStyles.wordWrappedMiniLabel);
            if(installed || files.HasState)
            {
                EditorGUILayout.Space(10);
                details=EditorGUILayout.Foldout(details,"检查与还原",true);
                if(details)
                {
                    using(new EditorGUI.DisabledScope(busy))
                    {
                        if(resolved && GUILayout.Button("检查当前着色器报错")) Execute(ValidateShaders);
                        if(!string.IsNullOrEmpty(report))EditorGUILayout.HelpBox(report,MessageType.Info);
                        if(files.HasState && GUILayout.Button("还原工程适配")) Execute(()=>Restore());
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
