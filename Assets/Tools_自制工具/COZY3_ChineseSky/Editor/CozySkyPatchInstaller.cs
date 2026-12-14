#if UNITY_EDITOR
using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace CozyChineseSkyPatch
{
    public sealed class CozySkyPatchInstaller : EditorWindow
    {
        const string PackageName = "com.distantlands.cozy.core";
        const string BackupFolder = "COZY_SkyPatch_Backups";
        string status = "适用于 COZY 3.6.2。安装时自动备份将被替换的文件。";

        [Serializable] sealed class Entry { public string path; public string payload; public string before; public string after; }
        [Serializable] sealed class Manifest { public string packageName; public string sourceVersion; public string patchVersion; public Entry[] entries; }
        [Serializable] sealed class PackageData { public string name; public string version; }
        [Serializable] sealed class Backup { public string directory; public string target; public bool[] existed; public Manifest manifest; }

        [MenuItem("Tools/COZY/中文与天空渐变")]
        static void Open()
        {
            var window = GetWindow<CozySkyPatchInstaller>("COZY 中文与天空渐变");
            window.minSize = new Vector2(390, 220);
            window.Show();
        }

        void OnGUI()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("COZY 3 · 中文与天空渐变", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("保留原界面和天气系统，增加可编辑天空渐变条及四套配色。", MessageType.Info);
            EditorGUILayout.LabelField(status, EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space(12);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating))
            {
                if (GUILayout.Button("安装汉化与天空渐变", GUILayout.Height(32))) Install();
                EditorGUILayout.Space(6);
                if (GUILayout.Button("恢复最近一次安装前的文件")) Restore();
            }
        }

        string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
        string Latest => Path.Combine(ProjectRoot, BackupFolder, "latest.json");
        string PayloadRoot => Path.Combine(ProjectRoot,
            Path.GetDirectoryName(AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(this))), "Payload");

        static string Hash(string file)
        {
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(file))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        static string Under(string directory, string relative)
        {
            if (string.IsNullOrEmpty(relative) || Path.IsPathRooted(relative)) throw new IOException("补丁路径无效。");
            string root = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(Path.Combine(root, relative));
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new IOException("补丁路径超出目标目录。");
            return full;
        }

        static void CopyFile(string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            if (File.Exists(to)) File.SetAttributes(to, FileAttributes.Normal);
            File.Copy(from, to, true);
            File.SetAttributes(to, FileAttributes.Normal);
        }

        void CopyPackage(string source, string target)
        {
            string[] files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                string relative = files[i].Substring(source.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Length + 1);
                if (i % 20 == 0) EditorUtility.DisplayProgressBar("COZY 中文与天空渐变", "复制现有插件：" + relative, i / (float)files.Length * 0.7f);
                CopyFile(files[i], Under(target, relative));
            }
        }

        void Install()
        {
            string staging = null;
            Backup backup = null;
            bool started = false;
            bool touchedExisting = false;
            try
            {
                Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Path.Combine(PayloadRoot, "manifest.json")));
                if (manifest == null || manifest.packageName != PackageName || manifest.sourceVersion != "3.6.2" || manifest.entries == null)
                    throw new IOException("安装文件不完整，请重新导入补丁资源包。");

                var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + PackageName + "/package.json");
                if (info == null || !Directory.Exists(info.resolvedPath))
                    throw new IOException("没有找到 COZY 包。请先保留并启用原来的 COZY 3.6.2。");
                string source = Path.GetFullPath(info.resolvedPath);
                PackageData package = JsonUtility.FromJson<PackageData>(File.ReadAllText(Path.Combine(source, "package.json")));
                if (package.name != PackageName || package.version != "3.6.2")
                    throw new IOException("此补丁对应 COZY 3.6.2，当前版本为 " + package.version + "。");

                bool allPatched = true;
                foreach (Entry e in manifest.entries)
                {
                    string payload = Under(PayloadRoot, e.payload);
                    if (!File.Exists(payload) || Hash(payload) != e.after) throw new IOException("补丁文件校验失败：" + e.path);
                    string file = Under(source, e.path);
                    string current = File.Exists(file) ? Hash(file) : "";
                    if (current != e.after) allPatched = false;
                    if (current != e.before && current != e.after)
                        throw new IOException("此文件与提供的原版不同，已停止安装以保留现有修改：\n" + e.path);
                }
                if (allPatched) { status = "当前已经安装此版本补丁。"; return; }

                string target = Path.Combine(ProjectRoot, "Packages", PackageName);
                bool embedded = string.Equals(Path.GetFullPath(target).TrimEnd(Path.DirectorySeparatorChar), source.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
                if (!embedded && Directory.Exists(target)) throw new IOException("项目内已有同名 COZY 目录，请先确认它的来源。");
                string backupDirectory = Path.Combine(ProjectRoot, BackupFolder, DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 6));
                Directory.CreateDirectory(backupDirectory);
                backup = new Backup { directory = backupDirectory, target = target, manifest = manifest, existed = new bool[manifest.entries.Length] };
                for (int i = 0; i < manifest.entries.Length; i++)
                {
                    Entry e = manifest.entries[i];
                    string file = Under(source, e.path);
                    backup.existed[i] = File.Exists(file);
                    if (backup.existed[i]) CopyFile(file, Under(backupDirectory, e.path));
                }
                File.WriteAllText(Path.Combine(backupDirectory, "backup.json"), JsonUtility.ToJson(backup, true));

                AssetDatabase.DisallowAutoRefresh();
                started = true;
                string applyRoot = target;
                if (!embedded)
                {
                    staging = Path.Combine(ProjectRoot, "Temp", "COZY_SkyPatch_" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(staging);
                    CopyPackage(source, staging);
                    applyRoot = staging;
                }
                else touchedExisting = true;

                foreach (Entry e in manifest.entries)
                    CopyFile(Under(PayloadRoot, e.payload), Under(applyRoot, e.path));
                foreach (Entry e in manifest.entries)
                    if (Hash(Under(applyRoot, e.path)) != e.after) throw new IOException("写入校验失败：" + e.path);

                if (!embedded)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    Directory.Move(staging, target);
                    staging = null;
                    touchedExisting = true;
                }
                File.WriteAllText(Latest, JsonUtility.ToJson(backup, true));
                status = "补丁已写入。等待 Unity 完成编译，再选择天气球 → 大气 → 配色预设。";
                Debug.Log("COZY 中文与天空渐变：已安装。打开天气球的大气模块，选择配色预设即可使用。备份：" + backupDirectory);
            }
            catch (Exception ex)
            {
                if (touchedExisting && backup != null) RestoreFiles(backup);
                status = ex.Message;
                Debug.LogError("COZY 补丁未完成：" + ex.Message);
            }
            finally
            {
                if (staging != null && Directory.Exists(staging)) Directory.Delete(staging, true);
                EditorUtility.ClearProgressBar();
                if (started)
                {
                    AssetDatabase.AllowAutoRefresh();
                    UnityEditor.PackageManager.Client.Resolve();
                    AssetDatabase.Refresh();
                }
                Repaint();
            }
        }

        static void RestoreFiles(Backup backup)
        {
            for (int i = 0; i < backup.manifest.entries.Length; i++)
            {
                Entry e = backup.manifest.entries[i];
                string target = Under(backup.target, e.path);
                if (backup.existed[i]) CopyFile(Under(backup.directory, e.path), target);
                else if (File.Exists(target)) { File.SetAttributes(target, FileAttributes.Normal); File.Delete(target); }
            }
        }

        void Restore()
        {
            bool started = false;
            try
            {
                if (!File.Exists(Latest)) { status = "当前项目没有本补丁的安装备份。"; return; }
                Backup backup = JsonUtility.FromJson<Backup>(File.ReadAllText(Latest));
                string expectedTarget = Path.Combine(ProjectRoot, "Packages", PackageName);
                if (backup == null || backup.manifest == null || backup.manifest.entries == null || backup.existed == null || backup.existed.Length != backup.manifest.entries.Length
                    || Path.GetFullPath(backup.target) != Path.GetFullPath(expectedTarget)) throw new IOException("备份记录无效。");
                for (int i = 0; i < backup.manifest.entries.Length; i++)
                {
                    Entry e = backup.manifest.entries[i];
                    string file = Under(backup.target, e.path);
                    if (!File.Exists(file) || Hash(file) != e.after)
                        throw new IOException("安装后此文件又有变化，已停止恢复以保留修改：\n" + e.path);
                    if (backup.existed[i] && !File.Exists(Under(backup.directory, e.path))) throw new IOException("备份文件缺失：" + e.path);
                }
                AssetDatabase.DisallowAutoRefresh();
                started = true;
                RestoreFiles(backup);
                File.Delete(Latest);
                status = "已恢复安装前的文件，等待 Unity 重新编译。自定义配色文件会保留。";
                Debug.Log("COZY：已恢复补丁安装前的文件。");
            }
            catch (Exception ex) { status = ex.Message; Debug.LogError("COZY 恢复未完成：" + ex.Message); }
            finally
            {
                if (started) { AssetDatabase.AllowAutoRefresh(); AssetDatabase.Refresh(); }
                Repaint();
            }
        }
    }
}
#endif
