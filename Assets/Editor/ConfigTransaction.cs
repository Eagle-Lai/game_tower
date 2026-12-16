using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using SimpleJSON;

namespace FTProject.EditorTools
{
    // Store the exact bytes read, including workbook formatting. Never roll back over newer edits.
    internal sealed class ConfigTransaction
    {
        private readonly string root;
        private readonly string directory;
        private readonly Dictionary<string, byte[]> before = new Dictionary<string, byte[]>();
        private readonly Dictionary<string, byte[]> after = new Dictionary<string, byte[]>();
        internal static readonly Encoding Utf8 = new UTF8Encoding(false);
        internal string Journal => Path.Combine(directory, "transaction.json");

        internal ConfigTransaction(string projectRoot, string output)
        {
            root = projectRoot;
            directory = output;
        }

        internal static string Hash(byte[] bytes)
        {
            if (bytes == null) return "-";
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        private string Resolve(string relative)
        {
            if (relative.Contains("\\") || relative.Contains(":") || relative.Split('/').Any(s => s == ".." || s == "." || s == "") ||
                !(relative.StartsWith("Luban/Config/Datas/", StringComparison.Ordinal) && relative.EndsWith(".xlsx", StringComparison.Ordinal) ||
                  relative.StartsWith("Assets/ConfigJson/", StringComparison.Ordinal) && relative.EndsWith(".json", StringComparison.Ordinal) ||
                  relative.StartsWith("Assets/Gen/", StringComparison.Ordinal) && relative.EndsWith(".cs", StringComparison.Ordinal) ||
                  relative == "Luban/BalanceDesign/balance_design.json" || relative == "Luban/BalanceDesign/editor_baseline.json"))
                throw new InvalidDataException("无效的配置文件路径 " + relative);
            return Path.Combine(root, relative);
        }

        private static byte[] Existing(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;
        internal byte[] Read(string relative)
        {
            if (!before.TryGetValue(relative, out var bytes))
                before[relative] = bytes = Existing(Resolve(relative));
            return bytes;
        }

        internal byte[] Required(string relative) => Read(relative) ?? throw new FileNotFoundException("缺少配置文件 " + relative);
        internal void Stage(string relative, byte[] bytes)
        {
            var old = Read(relative);
            if (Hash(old) != Hash(bytes)) after[relative] = bytes;
        }

        internal void StageText(string relative, string value) => Stage(relative, Utf8.GetBytes(value));

        internal static void Replace(string path, byte[] bytes)
        {
            if (bytes == null) { File.Delete(path); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + "~";
            try
            {
                File.WriteAllBytes(temp, bytes);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        private static void Record(string path, JSONNode journal, string phase)
        {
            journal["phase"] = phase;
            Replace(path, Utf8.GetBytes(journal.ToString(2)));
        }

        internal void Commit(Action readBack = null)
        {
            var journal = new JSONObject();
            journal["files"] = new JSONArray();
            journal["format"] = "UnityConfig-v1";
            var completed = new Stack<string>();
            foreach (var entry in before)
                if (Hash(Existing(Resolve(entry.Key))) != Hash(entry.Value))
                    throw new IOException("处理期间文件已被修改，请重新载入 " + entry.Key);
            foreach (var entry in after)
            {
                string key = entry.Key;
                if (before[key] != null) Replace(Path.Combine(directory, "backup", key), before[key]);
                var file = new JSONObject();
                file["path"] = key;
                file["before"] = Hash(before[key]);
                file["after"] = Hash(entry.Value);
                journal["files"].Add(file);
            }
            Record(Journal, journal, "writing");
            try
            {
                foreach (var entry in after)
                {
                    string path = Resolve(entry.Key);
                    if (Hash(Existing(path)) != Hash(before[entry.Key])) throw new IOException("文件已更新 " + path);
                    Replace(path, entry.Value);
                    completed.Push(entry.Key);
                }
                readBack?.Invoke();
                Record(Journal, journal, "committed");
            }
            catch (Exception error)
            {
                var failures = new List<string>();
                foreach (string key in completed)
                {
                    try
                    {
                        if (Hash(Existing(Resolve(key))) != Hash(after[key])) throw new IOException("文件已再次修改");
                        Replace(Resolve(key), before[key]);
                    }
                    catch (Exception e) { failures.Add(key + " " + e.Message); }
                }
                Record(Journal, journal, failures.Count == 0 ? "reverted" : "recovery_required");
                throw new IOException(error.Message + (failures.Count == 0 ? "，已撤回本次写入" :
                    "，请从 " + directory + " 手动恢复 " + string.Join(", ", failures)), error);
            }
        }

        internal void Rollback(string journalPath)
        {
            var original = JSON.Parse(File.ReadAllText(journalPath));
            if (original["format"].Value != "UnityConfig-v1" || original["phase"].Value != "committed" ||
                !original["files"].IsArray) throw new InvalidDataException("请选择由 Unity 编辑器生成且已提交的 transaction.json");
            foreach (var file in original["files"].Children)
            {
                string key = file["path"].Value;
                if (Hash(Read(key)) != file["after"].Value) throw new IOException("应用后已有新修改，无法回滚 " + key);
                var backup = file["before"].Value == "-" ? null :
                    File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(journalPath), "backup", key));
                if (Hash(backup) != file["before"].Value) throw new IOException("备份内容不匹配 " + key);
                Stage(key, backup);
            }
            Commit();
            Record(journalPath, original, "rolled_back");
        }
    }
}
