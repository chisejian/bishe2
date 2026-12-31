using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;

namespace Gafa.CozyDualColor.Editor
{
    // The editor supplies the PackageInfo path and AssetDatabase GUID resolver.
    // Keep the file transaction independent so it can be checked on an offline copy.
    internal sealed class DualFiles
    {
        const string Package = DualPatch.Package;
        const string Version = "GafaCzDuo-v2";
        const string Inventory = "package.tsv";
        const string Ticket = "state.tsv";
        const string ConfigList = "config.tsv";
        const string ConfigSha = "473bf6bd5955eab1fe31d534719e4635904c6a829b50a99e374edf7d77eee376";
        internal string Config => embedded + "-config";
        internal bool CopiedPackage => File.Exists(Path.Combine(active,Ticket)) &&
            File.ReadLines(Path.Combine(active,Ticket)).First().EndsWith("\tcopy",StringComparison.Ordinal);
        const string Folder = "CozyDual_Backups";
        const string Embedded = "Packages/" + Package;
        internal readonly string active, project, embedded;
        readonly Func<string,string> lookup;
        readonly Func<string,bool> writable;
        static readonly StringComparison Paths = Path.DirectorySeparatorChar == '\\' ?
            StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        internal bool HasState => Directory.Exists(active);
        internal bool HasCode => File.Exists(InPackage("lighting")) &&
            File.ReadAllText(InPackage("lighting")).Contains("#define " + DualPatch.Marker + " 1");
        internal bool IsCurrent => HasCode && File.ReadAllText(InPackage("lighting")).Contains("#define " + DualPatch.CurrentMarker + " 1");
        internal bool HasGrass => File.Exists(InPackage("grassShader"));
        internal static DualPatch.Target Spec(string role) => DualPatch.Targets.Single(x=>x.role==role);
        static bool InURP(string role) => role=="lighting" || role=="grassShader" || role=="grassMeta";
        static bool Generated(string role) => role=="grassShader" || role=="grassMeta";
        static string Relative(string role) => Generated(role)
            ? DualPatch.GrassShader + (role=="grassMeta" ? ".meta" : "") : Spec(role).name;
        string InPackage(string role) => Path.Combine(embedded, Relative(role));
        static string Norm(string path) => Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
        static void Check(bool ok,string why) { if (!ok) throw new InvalidOperationException(why); }
        static void CheckLink(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("为保护共享目录，跳过链接或联接点 " + path);
        }
        void CheckTree(string path)
        {
            string parent=Norm(path);
            Check(parent.StartsWith(project+Path.DirectorySeparatorChar, Paths),"路径超出工程范围。");
            while (!string.Equals(parent,project,Paths))
            {
                if (File.Exists(parent) || Directory.Exists(parent)) CheckLink(parent);
                parent = Path.GetDirectoryName(parent);
            }
        }
        static string Hash(string p) => File.Exists(p) ? DualPatch.Digest(File.ReadAllBytes(p)) : "-";
        static string Key(string path) => Convert.ToBase64String(Encoding.UTF8.GetBytes(path));
        static string Value(string key) => Encoding.UTF8.GetString(Convert.FromBase64String(key));
        internal DualFiles(string root, Func<string,string> guidToPath, Func<string,bool> canWrite)
        {
            project=Norm(root);
            embedded=Norm(Path.Combine(project,Embedded));
            active=Path.Combine(project,Folder,"Active");
            lookup=guidToPath;
            writable=canWrite;
        }

        string AssetPath(string role,bool forWrite=true)
        {
            var spec=Spec(role);
            string path=lookup(spec.id);
            Check(!string.IsNullOrEmpty(path) && path.StartsWith("Assets/",StringComparison.Ordinal)
                && string.Equals(Path.GetExtension(path),Path.GetExtension(spec.name),StringComparison.OrdinalIgnoreCase),
                "按 GUID 找不到 " + spec.name);
            string full=Norm(Path.Combine(project,path));
            Check(full.StartsWith(Path.Combine(project,"Assets")+Path.DirectorySeparatorChar,Paths) &&
                File.Exists(full),"未找到 " + path);
            CheckTree(full);
            Check(File.Exists(full+".meta") && File.ReadLines(full+".meta").Any(x=>x.Trim()=="guid: "+spec.id),
                "资源标识不一致 " + path);
            if(forWrite)Check(writable(path),"不可编辑 "+spec.name);
            return full;
        }

        internal sealed class Change
        {
            internal string role, path, prior, after;
            internal byte[] bytes, source;
        }
        internal sealed class Plan
        {
            internal string packagePath, configPath;
            internal bool newPackage;
            internal readonly List<Change> changes=new List<Change>();
            internal readonly List<string> skipped=new List<string>();
            internal bool Grass => changes.Any(c=>c.role=="grass");
            internal int Extras => changes.Count(c=>!InURP(c.role) && c.role!="grass");
            internal void Add(string role,string path,byte[] before,byte[] after)
            {
                changes.Add(new Change{role=role,path=path,source=before,bytes=after,
                    prior=before==null ? "-" : DualPatch.Digest(before), after=DualPatch.Digest(after)});
            }
        }

        static bool IsCompleteEmbeddedUrp(string path, string version)
        {
            string manifest=Path.Combine(path,"package.json");
            if(!Directory.Exists(path) || !File.Exists(manifest)) return false;
            string json=File.ReadAllText(manifest);
            if(!System.Text.RegularExpressions.Regex.IsMatch(json,
                    "\"name\"\\s*:\\s*\""+System.Text.RegularExpressions.Regex.Escape(Package)+"\"",
                    System.Text.RegularExpressions.RegexOptions.CultureInvariant) ||
               !System.Text.RegularExpressions.Regex.IsMatch(json,
                    "\"version\"\\s*:\\s*\""+System.Text.RegularExpressions.Regex.Escape(version)+"\"",
                    System.Text.RegularExpressions.RegexOptions.CultureInvariant)) return false;
            foreach(string role in new[]{"lighting","gi"})
            {
                var spec=Spec(role);
                string file=Path.Combine(path,spec.name);
                if(!File.Exists(file) || !DualPatch.Matches(File.ReadAllBytes(file),spec)) return false;
            }
            return true;
        }

        internal bool OriginalUrp => IsCompleteEmbeddedUrp(embedded,"17.3.0");
        internal bool ExistsLighting => File.Exists(InPackage("lighting"));
        internal string RestoreLightingOnly(string header,bool write)
        {
            CheckTree(active);
            CheckTree(embedded);
            string ticket=Path.Combine(active,Ticket);
            string backup=Path.Combine(active,"lighting.orig");
            string seal=Path.Combine(active,"state.sha256");
            foreach(var path in new[]{ticket,backup,seal,InPackage("lighting"),InPackage("gi")})
            {
                CheckTree(path);
                Check(File.Exists(path),"缺少文件 "+path);
            }
            Check(File.ReadAllText(seal).Trim()==Hash(ticket),"安装记录校验失败。");
            var row=File.ReadAllLines(ticket).Where(x=>x.StartsWith("lighting\t",StringComparison.Ordinal)).ToArray();
            Check(row.Length==1,"缺少唯一的 lighting 安装记录。");
            var cols=row[0].Split('\t');
            Check(cols.Length==3 && Hash(backup)==cols[1],"原始光照备份不匹配。");
            Check(OriginalUrp,"不是已核对的 URP 17.3.0 原始文件，保留现有改动。");
            byte[] old=File.ReadAllBytes(backup);
            Check(DualPatch.Matches(old,Spec("lighting")),"备份版本不匹配。");
            string dest=InPackage("lighting");
            byte[] previous=File.ReadAllBytes(dest);
            Check(DualPatch.Matches(previous,Spec("lighting")),"本机光照文件发生变化。");
            string src=DualPatch.Lighting(DualPatch.Decode(old),DualPatch.Decode(File.ReadAllBytes(InPackage("gi"))),header);
            byte[] next=DualPatch.EncodeLike(old,src);
            Check(DualPatch.Digest(next)==cols[2],"无法复现上次安装的光照代码，未写入。");
            if(write)
            {
                Put(dest,next,DualPatch.Digest(previous));
                Check(Hash(dest)==cols[2],"写入后校验失败。");
            }
            return "发现旧安装记录，但 Lighting.hlsl 已回到原版。原始文件、备份和待修复内容均已核对。";
        }
        internal Plan Inspect(string urp, string version, bool registry, bool grass, string header, string configPath)
        {
            Check(!HasState,"已有安装记录。请先还原，不能重复覆盖。");
            Check(version=="17.3.0","此版只匹配 URP 17.3.0，当前为 "+version+"。");
            string sourcePath=Norm(urp);
            bool copyPackage=registry;
            // Package Manager can briefly report a Built-in package while an existing project copy
            // is being resolved. Reuse it only after its manifest and two protected URP sources
            // prove that it is the exact supported 17.3.0 package; never overwrite a collision.
            if(copyPackage && (Directory.Exists(embedded) || File.Exists(embedded)))
            {
                Check(IsCompleteEmbeddedUrp(embedded,version),
                    "检测到 URP 目标路径冲突，未覆盖任何文件。\n目标路径："+embedded+
                    "\n项目根目录："+project+"\nUnity 当前解析路径："+sourcePath+
                    "\n请检查该目录是否为完整的 URP 17.3.0；工具不会自动删除或覆盖它。");
                copyPackage=false;
                sourcePath=embedded;
            }
            var plan=new Plan{packagePath=sourcePath,newPackage=copyPackage};
            CheckTree(active);
            CheckTree(embedded);
            if (copyPackage)
            {
                Check(!HasCode,"已检测到适配代码。");
                CheckTree(Config);
                if(!string.IsNullOrEmpty(configPath) && !string.Equals(Norm(configPath),Config,Paths))
                {
                    Check(!Directory.Exists(Config) && !File.Exists(Config), "Packages 已有配置包，未覆盖。");
                    plan.configPath=Norm(configPath);
                    Check(!active.StartsWith(plan.configPath+Path.DirectorySeparatorChar,Paths) &&
                        !Config.StartsWith(plan.configPath+Path.DirectorySeparatorChar,Paths), "配置包路径无效。");
                    Check(File.Exists(Path.Combine(plan.configPath,"package.json")),"未找到本机 URP 配置包。");
                    string conf=Path.Combine(plan.configPath,"Runtime/ShaderConfig.cs.hlsl");
                    Check(DualPatch.Digest(DualPatch.Utf8.GetBytes(DualPatch.Decode(File.ReadAllBytes(conf))))==ConfigSha,
                        "URP 配置与检查包不同，未覆盖。");
                }
                Check(!embedded.StartsWith(plan.packagePath+Path.DirectorySeparatorChar,Paths) &&
                    !active.StartsWith(plan.packagePath+Path.DirectorySeparatorChar,Paths), "URP 路径无效。");
            }
            else Check(string.Equals(plan.packagePath,embedded,Paths),"仅支持注册表版本或工程内嵌 URP，不修改共享路径。");
            Check(File.Exists(Path.Combine(plan.packagePath,"package.json")), "缺少完整的本机 URP 包："+plan.packagePath);
            Func<string,byte[]> read=role=>{
                var t=Spec(role);
                string path=Path.Combine(plan.packagePath,t.name);
                var bytes=File.ReadAllBytes(path);
                Check(DualPatch.Matches(bytes,t), t.name+" 与正式工程检查包不同，未覆盖。");
                return bytes;
            };
            var lighting=read("lighting");
            var text=DualPatch.Lighting(DualPatch.Decode(lighting),DualPatch.Decode(read("gi")),header);
            if(!copyPackage)
            {
                CheckTree(InPackage("lighting"));
                Check((File.GetAttributes(InPackage("lighting")) & FileAttributes.ReadOnly)==0,"内嵌 URP 为只读。");
            }
            plan.Add("lighting",InPackage("lighting"),lighting,DualPatch.EncodeLike(lighting,text));
            foreach(var spec in DualPatch.Targets)
            {
                if (spec.name.Contains("/") || (spec.role=="grass" && !grass)) continue;
                try
                {
                    string full=AssetPath(spec.role);
                    byte[] source=File.ReadAllBytes(full);
                    if(spec.role!="grass") Check(DualPatch.Matches(source,spec),spec.name+" 已改动，保留当前文件");
                    var patched=spec.role=="grass" ? DualPatch.SwapGrass(source,true) :
                        DualPatch.EncodeLike(source,DualPatch.Asset(spec.role,DualPatch.Decode(source)));
                    if(spec.role=="grass")
                    {
                        Check(string.IsNullOrEmpty(lookup(DualPatch.GrassId)), "Grass01 专用着色器 GUID 已占用");
                        Check(!File.Exists(Path.Combine(plan.packagePath,DualPatch.GrassShader)) &&
                              !File.Exists(Path.Combine(plan.packagePath,DualPatch.GrassShader+".meta")), "已存在同名草着色器");
                        if(!copyPackage) CheckTree(InPackage("grassShader"));
                        string shader=DualPatch.BuildGrass(DualPatch.Decode(read("unlit")),DualPatch.Decode(read("forward")));
                        string meta="fileFormatVersion: 2\nguid: "+DualPatch.GrassId+
                         "\nShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n";
                        plan.Add("grassShader",InPackage("grassShader"),null,DualPatch.Utf8.GetBytes(shader));
                        plan.Add("grassMeta",InPackage("grassMeta"),null,DualPatch.Utf8.GetBytes(meta));
                    }
                    plan.Add(spec.role,full,source,patched);
                }
                catch(Exception e) when (e is IOException || e is InvalidOperationException ||
                    e is UnauthorizedAccessException || e is DecoderFallbackException || e is InvalidDataException)
                {
                    plan.skipped.Add(e.Message);
                }
            }
            return plan;
        }

        static IEnumerable<string> Walk(string dir)
        {
            CheckLink(dir);
            foreach(string file in Directory.GetFiles(dir)) {CheckLink(file);yield return file;}
            foreach(string folder in Directory.GetDirectories(dir))
                foreach(string file in Walk(folder)) yield return file;
        }

        // Same-volume staging. The registry cache is always read-only to this tool.
        static void CopyPackage(string source,string stage)
        {
            Directory.CreateDirectory(stage);
            foreach(string f in Walk(source))
            {
                string path=Path.Combine(stage,f.Substring(source.Length+1));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.Copy(f,path,false);
                File.SetAttributes(path,FileAttributes.Normal);
            }
        }

        static void SavePackageList(string dir,string file)
        {
            using(var output=new StreamWriter(file,false,DualPatch.Utf8))
                foreach(var f in Walk(dir))
                    output.WriteLine(Key(f.Substring(dir.Length+1).Replace('\\','/')) + "\t" + Hash(f));
        }

        void VerifyPackage(string packagePath, string inventoryFile)
        {
            var files = new Dictionary<string,string>(StringComparer.Ordinal);
            foreach(var row in File.ReadAllLines(Path.Combine(active,inventoryFile)))
            {
                var parts=row.Split('\t');
                files.Add(Value(parts[0]),parts[1]);
            }
            foreach(string f in Walk(packagePath))
            {
                var path=f.Substring(packagePath.Length+1).Replace('\\','/');
                // Unity may supply missing metadata on embedding. It stays with the archived package.
                if (!files.TryGetValue(path,out var digest) && path.EndsWith(".meta",StringComparison.Ordinal)) continue;
                Check(digest!=null && (path.EndsWith(".meta",StringComparison.Ordinal) || Hash(f)==digest),
                    "内嵌 URP 新增或改动了文件，未移动。请先保留并移出你的改动，再还原。文件为 " + path);
                files.Remove(path);
            }
            Check(!files.Keys.Any(x=>!x.EndsWith(".meta",StringComparison.Ordinal)),"内嵌 URP 有文件缺失，未自动移动。");
        }

        static void Put(string dest,byte[] bytes,string expected)
        {
            Check(Hash(dest)==expected,"文件在检查后发生变化，停止写入 " + dest);
            string temp=Path.Combine(Path.GetDirectoryName(dest),".cz"+Guid.NewGuid().ToString("N")+".tmp");
            try
            {
                File.WriteAllBytes(temp,bytes);
                if(expected=="-") File.Move(temp,dest);
                else File.Replace(temp,dest,null);
            }
            finally { if(File.Exists(temp)) File.Delete(temp); }
        }
        // Only the two active ASE translucency paths need an additional pass through the color functions.
        internal string CompleteExtras(bool undo)
        {
            string dir=Path.Combine(project,Folder,"Extras_V12");
            CheckTree(dir);
            if(undo&&!Directory.Exists(dir))return "";
            var notes=new List<string>();
            int hit=0;
            foreach(string role in new[]{"pw","gafa","card","cluster","bgs","poly"})
            {
                var spec=Spec(role);
                var back=Path.Combine(dir,role+".orig");
                if(undo&&!File.Exists(back))continue;
                if(!undo && string.IsNullOrEmpty(lookup(spec.id)))
                {notes.Add("未找到 "+spec.name);continue;}
                try
                {
                    CheckTree(back);
                    string path=AssetPath(role,false);
                    var live=File.ReadAllBytes(path);
                    var src=DualPatch.Decode(live);
                    if(undo)
                    {
                        var bytes=File.ReadAllBytes(back);
                        Check(DualPatch.Matches(bytes,spec),"备份不匹配 "+spec.name);
                        var original=DualPatch.Decode(bytes);
                        if(src==original)continue;
                        Check(src==DualPatch.Asset(role,original),"还原前检测到其他修改 "+spec.name);
                        Check(AssetPath(role)==path,"路径变化 "+spec.name);
                        Put(path,bytes,DualPatch.Digest(live));
                        continue;
                    }
                    if(DualPatch.Matches(live,spec))
                    {
                        var next=DualPatch.EncodeLike(live,DualPatch.Asset(role,src));
                        Check(AssetPath(role)==path,"路径变化 "+spec.name);
                        Directory.CreateDirectory(dir);
                        if(!File.Exists(back))Put(back,live,"-");
                        Check(Hash(back)==DualPatch.Digest(live),"备份不匹配 "+spec.name);
                        Put(path,next,DualPatch.Digest(live));
                        Check(Hash(path)==DualPatch.Digest(next),"写入校验失败 "+spec.name);
                        if(role=="poly")notes.Add("Polytope 植被已补齐");
                        hit++;
                    }
                    else if(src.Contains(DualPatch.CurrentMarker) && (src.Contains("CzDuo")||src.Contains("CzShade7"))){hit++;if(role=="poly")notes.Add("Polytope 植被已接入");}
                    else notes.Add("未覆盖其他版本 "+spec.name);
                }
                catch(Exception e){if(undo)throw;notes.Add(e.Message);}
            }
            if(undo)Directory.Move(dir,dir+"-Restored-"+Guid.NewGuid().ToString("N"));
            return "Gaia、GAFA 与植被专项代码匹配 "+hit+" 项。"+string.Join("；",notes);
        }
        string BkFolder => Path.Combine(project,Folder,"BK_V11");
        internal bool BkActive => Directory.Exists(BkFolder);
        static string UpgradeBk(string role,string original)
        {
            string old=DualPatch.Asset(role,original);
            string next=old.Replace("Light czKey = GetMainLight(inputData.shadowCoord);",
                "Light czKey = GetMainLight(inputData.shadowCoord); // BK_COZY_V11")
                .Replace("if (_GafaCzDuoV2.x == 0.0 && _GafaCzDuoV2.y == 0.0)",
                "if (_GafaCzDuoV2.x == 0.0 && _GafaCzDuoV2.y == 0.0 && _CzShade5.w == 0.0 && _CzShape5.z == 0.0)")
                .Replace("float3 czDir = CzDuoDirect(czKey.color);",
                "czKey = GetMainLight(inputData.shadowCoord, inputData.positionWS, CalculateShadowMask(inputData));\n                            float3 czDir = CzDuoDirect(czKey.color);")
                .Replace("CzDuoAmbient(inputData.bakedGI)","CzShade7(inputData.bakedGI,czKey,abs(dot(inputData.normalWS,czKey.direction)))");
            Check(next.Contains("BK_COZY_V11") && next.Contains("CzShade7(") && next.Contains("CalculateShadowMask(inputData)") && next.Contains("_CzShape5.z == 0.0"),"BK 注入位置不匹配。");
            return next;
        }
        internal static bool KnownShaderSource(string role,byte[] bytes)
        {
            if(role!="leaf" && role!="imp" && role!="poly")return false;
            string raw=BkText(bytes);
            const string anchor="SUM_LIGHT_TRANSLUCENCY( GetMainLight( inputData.shadowCoord ) );";
            string original=(role=="poly"?raw:raw.Replace(UpgradeBk(role,anchor),anchor)).Replace(DualPatch.Asset(role,anchor),anchor);
            if(DualPatch.Digest(DualPatch.Utf8.GetBytes(original))!=Spec(role).sha)return false;
            return raw==original || raw==DualPatch.Asset(role,original) || (role!="poly" && raw==UpgradeBk(role,original));
        }
        static string BkText(byte[] b)=>DualPatch.Decode(b);
        internal string SyncBk(bool undo)
        {
            CheckTree(BkFolder);
            if(!undo)
            {
                Check(IsCurrent,"请先安装统一受光。");
                string code=File.ReadAllText(InPackage("lighting"));
                Check(code.Contains("mainLight.color = CzDuoDirect(mainLight.color)") && code.Contains("CzShade7(inputData.bakedGI") && code.Contains("CzGlow5(inputData.positionWS"),"URP 受光代码不完整。");
                foreach(var pair in new string[][] {new[]{"8665be1c16705ae6b7ccadbce6a33b0b","BK_Grass.shader","3200c8a3488bed5915cdc0326d94218cae808350c4b497785c10cabc5b1c4c8f"},
new[]{"9649d1f91c4d57cf9516e2cf516d9f2c","BK_StandardLayer.shader","7265b9c4d50d02d1486a13c027a4098a10e4efb7f08dfc735b718db0ce92408c"},
new[]{"caa1b7f949505078bd2a8bba1630857c","BK_VegetationTrunk.shader","9ca1c4d768fa850a8ed130763268874e57fc621f6ac0387372c15173fbaad52c"}})
                {
                    var path=lookup(pair[0]);
                    Check(!string.IsNullOrEmpty(path)&&path.StartsWith("Assets/",StringComparison.Ordinal) && File.Exists(path),"未找到 "+pair[1]);
                    string src=BkText(File.ReadAllBytes(path));
                    Check(DualPatch.Digest(DualPatch.Utf8.GetBytes(src))==pair[2] && src.Contains("UniversalFragmentPBR( inputData, surfaceData)") && src.Contains("ShaderLibrary/Lighting.hlsl"),pair[1]+" 与核对版本不同，已停止。");
                }
            }
            var changes=new List<Change>();
            var notes=new List<string>();
            int passed=3;
            foreach(string role in new[]{"leaf","imp"})
            {
                string label=role=="leaf"?"树叶":"远景替身";
                try
                {
                string back=Path.Combine(BkFolder,role+".orig");
                if(undo && !File.Exists(back))continue;
                string path=AssetPath(role,false);
                byte[] live=File.ReadAllBytes(path);
                var spec=Spec(role);
                string raw=BkText(live);
                const string anchor="SUM_LIGHT_TRANSLUCENCY( GetMainLight( inputData.shadowCoord ) );";
                string block=DualPatch.Asset(role,anchor);
                string original=raw.Replace(UpgradeBk(role,anchor),anchor).Replace(block,anchor);
                Check(DualPatch.Digest(DualPatch.Utf8.GetBytes(original))==spec.sha,spec.name+" 含其他修改，未覆盖。");
                string next=UpgradeBk(role,original);
                CheckTree(back);
                if(File.Exists(back))
                {
                    byte[] saved=File.ReadAllBytes(back);
                    string prior=BkText(saved);
                    Check(prior==original || prior==DualPatch.Asset(role,original),"BK 备份不匹配。");
                    Check(raw==next || raw==prior,"BK 文件发生变化，未覆盖。");
                    if(!undo && raw!=next)Check(AssetPath(role)==path,"路径变化 "+spec.name);
                    if(undo)
                    {
                        if(raw!=prior){Check(AssetPath(role)==path,"路径变化 "+spec.name);changes.Add(new Change{path=path,source=live,bytes=saved});}
                        continue;
                    }
                }
                else
                {
                    Check(raw==original || raw==DualPatch.Asset(role,original),"缺少 BK 原始备份。");
                    Check(AssetPath(role)==path,"路径变化 "+spec.name);
                    Directory.CreateDirectory(BkFolder);
                    Put(back,live,"-");
                    Check(Hash(back)==DualPatch.Digest(live),"BK 备份校验失败。");
                }
                if(raw!=next)
                {
                    var nextBytes=DualPatch.EncodeLike(live,next);
                    Put(path,nextBytes,DualPatch.Digest(live));
                    Check(Hash(path)==DualPatch.Digest(nextBytes),"写入校验失败 "+spec.name);
                }
                notes.Add(label+(raw==next?"已接入":"已补齐"));
                passed++;
                }
                catch(Exception ex)
                {
                    if(undo)throw;
                    notes.Add(label+"未完成："+ex.Message);
                }
            }
            if(!undo)return "BK "+passed+"/5。"+string.Join("；",notes);
            var applied=new List<Change>();
            try
            {
                foreach(var c in changes)
                {
                    Put(c.path,c.bytes,DualPatch.Digest(c.source));
                    applied.Add(c);
                    Check(Hash(c.path)==DualPatch.Digest(c.bytes),"BK 写入校验失败。");
                }
                if(undo && BkActive)Directory.Move(BkFolder,BkFolder+"-Restored-"+Guid.NewGuid().ToString("N"));
            }
            catch
            {
                applied.Reverse();
                foreach(var c in applied)Put(c.path,c.source,DualPatch.Digest(c.bytes));
                throw;
            }
            return "已撤回 BK 透光补丁。";
        }
        internal void Install(Plan p)
        {
            Check(!HasState, "检测到其他安装，已停止。");
            CheckTree(active);
            string working=Path.Combine(project,Folder,"Stage-"+Guid.NewGuid().ToString("N").Substring(0,10));
            var stage=Path.Combine(working,"URP");
            Directory.CreateDirectory(working);
            bool armed=false;
            try
            {
                var rows=new List<string>{Version+"\t"+(p.newPackage?"copy":"existing")};
                var paths=new List<string>{"Role\tGUID\tPath at install\tOriginal SHA-256\tInstalled SHA-256"};
                if(p.newPackage) CopyPackage(p.packagePath,stage);
                if(p.configPath!=null)
                {
                    var cfgStage=Path.Combine(working,"Config");
                    CopyPackage(p.configPath,cfgStage);
                    SavePackageList(cfgStage,Path.Combine(working,ConfigList));
                }
                foreach(var c in p.changes)
                {
                    if(!InURP(c.role)) Check(AssetPath(c.role)==c.path, "资产已移动，请重新检查。");
                    if(c.source!=null)
                    {
                        var backup=Path.Combine(working,c.role+".orig");
                        File.WriteAllBytes(backup,c.source);
                        Check(Hash(backup)==c.prior,"备份校验未通过 "+c.role);
                    }
                    var id = Generated(c.role) ? DualPatch.GrassId : Spec(c.role).id;
                    paths.Add(string.Join("\t", c.role, id, c.path.Substring(project.Length+1), c.prior, c.after));
                    rows.Add(c.role+"\t"+c.prior+"\t"+c.after);
                    if(p.newPackage && InURP(c.role)) Put(Path.Combine(stage,Relative(c.role)),c.bytes,c.prior);
                    else Check(Hash(c.path)==c.prior,"文件刚被改动，请重试 " + c.path);
                }
                if(p.newPackage) SavePackageList(stage,Path.Combine(working,Inventory));
                File.WriteAllLines(Path.Combine(working,"skipped.txt"),p.skipped,DualPatch.Utf8);
                File.WriteAllLines(Path.Combine(working,"paths.tsv"),paths,DualPatch.Utf8);
                File.WriteAllLines(Path.Combine(working,Ticket),rows,DualPatch.Utf8);
                File.WriteAllText(Path.Combine(working,"state.sha256"),Hash(Path.Combine(working,Ticket)),DualPatch.Utf8);
                Directory.Move(working,active);
                armed=true;
                if(p.configPath!=null) Directory.Move(Path.Combine(active,"Config"),Config);
                if(p.newPackage) Directory.Move(Path.Combine(active,"URP"),embedded);
                foreach(var c in p.changes)
                    if(!p.newPackage || !InURP(c.role)) Put(c.path,c.bytes,c.prior);
                foreach(var c in p.changes) Check(Hash(c.path)==c.after, "写入验证失败 " + c.path);
            }
            catch(Exception ex)
            {
                if(armed)
                {
                    try { Restore(); }
                    catch(Exception undo) { throw new IOException("安装中断，备份仍在 "+active+"。还原提示为 "+undo.Message,ex); }
                }
                else if(Directory.Exists(working)) Directory.Delete(working,true);
                throw;
            }
        }

        internal string[] Skipped()
        {
            string f=Path.Combine(active,"skipped.txt");
            return File.Exists(f) ? File.ReadAllLines(f) : Array.Empty<string>();
        }
        internal string Restore()
        {
            CheckTree(active);
            CheckTree(embedded);
            Check(File.ReadAllText(Path.Combine(active,"state.sha256"))==Hash(Path.Combine(active,Ticket)),
                "还原记录已损坏，请保留备份并检查 paths.tsv。");
            string[] lines=File.ReadAllLines(Path.Combine(active,Ticket));
            Check(lines.Length>=2 && (lines[0]==Version+"\tcopy" || lines[0]==Version+"\texisting"),"还原记录不完整。");
            bool owned=lines[0].EndsWith("\tcopy",StringComparison.Ordinal);
            string archived=Path.Combine(active,"URP");
            // Validate every path, backup and current hash before touching the first live asset.
            if(owned && !Directory.Exists(archived)) VerifyPackage(embedded,Inventory);
            bool configOwned=owned && File.Exists(Path.Combine(active,ConfigList));
            string cfgArchive=Path.Combine(active,"Config");
            if(configOwned && !Directory.Exists(cfgArchive))
            {
                CheckTree(Config);
                VerifyPackage(Config,ConfigList);
            }
            var changes=new List<Change>();
            var seen=new HashSet<string>();
            foreach(string line in lines.Skip(1))
            {
                string[] cols=line.Split('\t');
                string role=cols[0];
                Check(cols.Length==3 && seen.Add(role) && (InURP(role) || !Spec(role).name.Contains("/")),"无效的还原项。");
                if(owned && InURP(role)) continue;
                string path=InURP(role) ? InPackage(role) : AssetPath(role);
                CheckTree(path);
                string current=Hash(path);
                if(current==cols[1]) continue; // Recovery after a partial apply or restore.
                if(role=="grass")
                {
                    // Verify the original backup independently of the editable material.
                    byte[] oldGrass=File.ReadAllBytes(Path.Combine(active,"grass.orig"));
                    Check(DualPatch.Digest(oldGrass)==cols[1],"Grass01 原始备份校验失败。");
                    DualPatch.SwapGrass(oldGrass,true); // Verify original shader and single-material YAML.
                    byte[] liveGrass=File.ReadAllBytes(path);
                    Check(DualPatch.Digest(liveGrass)==current,"Grass01 刚被修改，请重试。");
                    byte[] restoredGrass=current==cols[2] ? oldGrass : DualPatch.SwapGrass(liveGrass,false,true);
                    string restoredHash=DualPatch.Digest(restoredGrass);
                    if(restoredHash!=current)
                        changes.Add(new Change{role=role,path=path,bytes=restoredGrass,source=liveGrass,
                            after=current,prior=restoredHash});
                    continue;
                }
                Check(current==cols[2],"安装后你修改了 "+Path.GetFileName(path)+"。为防止丢失编辑，已停止还原。请先另存改动，再恢复到安装后版本。");
                byte[] original=null;
                if(!Generated(role))
                {
                    string backup=Path.Combine(active,role+".orig");
                    original=File.ReadAllBytes(backup);
                    Check(DualPatch.Digest(original)==cols[1] && DualPatch.Matches(original,Spec(role)),"原始备份校验失败 " + role);
                }
                changes.Add(new Change{role=role,path=path,bytes=original,after=current,prior=cols[1]});
            }
            Check(seen.Contains("lighting"),"缺少必要的安装记录。");
            // Archive the exact currently edited material before changing its reference.
            foreach(var c in changes.Where(c=>c.role=="grass"))
            {
                string backup=Path.Combine(active,"grass.before-restore-"+c.after+".mat.bak");
                if(!File.Exists(backup)) Put(backup,c.source,"-");
                Check(Hash(backup)==c.after,"当前 Grass01 备份校验失败。");
            }
            changes.Reverse();
            foreach(var c in changes)
            {
                if(Generated(c.role))
                {
                    Check(Hash(c.path)==c.after,"生成文件刚刚被改动，未移走。");
                    File.Move(c.path,Path.Combine(active,c.role+".saved"));
                }
                else Put(c.path,c.bytes,c.after);
                Check(Hash(c.path)==c.prior,"还原后校验失败 " + c.path);
            }
            if(owned && !Directory.Exists(archived)) Directory.Move(embedded,archived);
            if(configOwned && !Directory.Exists(cfgArchive)) Directory.Move(Config,cfgArchive);
            string saved=Path.Combine(project,Folder,"Restored-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,4));
            Directory.Move(active,saved);
            return saved;
        }
    }
}
