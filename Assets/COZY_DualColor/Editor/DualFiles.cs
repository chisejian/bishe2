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

        string AssetPath(string role)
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
            Check(writable(path) && (File.GetAttributes(full)&FileAttributes.ReadOnly)==0, "已修改未保存、只读或被锁定 " + path);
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
