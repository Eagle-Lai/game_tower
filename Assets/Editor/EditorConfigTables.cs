using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml.Linq;
using SimpleJSON;

namespace FTProject.EditorTools
{
    // Read only registered workbooks, in __tables__ order. Ignore backups and legacy directories.
    internal sealed class EditorConfigTables
    {
        private const string Data = "Luban/Config/Datas/";
        private const string IntList = "(list#sep=,),int";
        private const string Lines = "(list#sep=|),string";
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private readonly ConfigTransaction tx;
        private readonly Dictionary<string, List<EditorWorkbook>> books = new Dictionary<string, List<EditorWorkbook>>();
        internal readonly JSONObject Tables = new JSONObject();
        internal readonly Dictionary<string, string> Classes = new Dictionary<string, string>();

        internal EditorConfigTables(ConfigTransaction transaction, CancellationToken cancel = default, string only = null)
        {
            tx = transaction;
            var manifest = Open("__tables__.xlsx", true);
            foreach (var def in manifest.Rows)
            {
                string name = manifest.Get(def, "full_name").Trim().ToLowerInvariant();
                if (only != null && name != only) continue;
                string index = manifest.Get(def, "index").Trim(), mode = manifest.Get(def, "mode").Trim();
                if ((index != "" && index != "id") || (mode != "" && mode != "map") ||
                    manifest.Get(def, "patch_input") != "" || manifest.Get(def, "output") != "")
                    throw new InvalidDataException(name + " 的索引、分支或输出方式与工程现有配置不兼容");
                Classes.Add(name, manifest.Get(def, "value_type").Trim());
                var list = new List<EditorWorkbook>();
                books.Add(name, list);
                var ids = new HashSet<string>();
                var rows = new JSONArray();
                Tables[name] = rows;
                foreach (string input in manifest.Get(def, "input").Split(','))
                {
                    cancel.ThrowIfCancellationRequested();
                    var book = Open(input.Trim().Replace('\\', '/'));
                    if (list.Count > 0 && (book.Fields.Count != list[0].Fields.Count ||
                        list[0].Fields.Any(f => !book.Fields.Contains(f) || book.TypeOf(f) != list[0].TypeOf(f))))
                        throw new InvalidDataException(book.PathName + " 字段定义与 " + list[0].PathName + " 不一致");
                    list.Add(book);
                    foreach (var line in book.Rows)
                    {
                        var row = ParseRow(book, line);
                        if (!ids.Add(row["id"].Value)) throw new InvalidDataException(book.PathName + " 重复 id " + row["id"]);
                        rows.Add(row);
                    }
                }
                if (rows.Count == 0) throw new InvalidDataException(name + " 没有数据行");
            }
            if (only != null && !Tables.HasKey(only)) throw new InvalidDataException("未登记配置表 " + only);
        }

        private EditorWorkbook Open(string input, bool manifest = false)
        {
            string path = Data + input;
            try { return new EditorWorkbook(path, tx.Required(path), manifest); }
            catch (Exception e) { throw new InvalidDataException(path + " 读取失败，若被占用请先关闭表格。" + e.Message, e); }
        }

        internal EditorWorkbook Schema(string table) => books[table][0];

        private static JSONNode ParseRow(EditorWorkbook book, XElement line)
        {
            var row = new JSONObject();
            foreach (string field in book.Fields)
            {
                try { row[field] = ParseValue(book.TypeOf(field), book.Get(line, field)); }
                catch (Exception e)
                {
                    throw new InvalidDataException(book.PathName + " 第 " + (string)line.Attribute("r") +
                        " 行字段 " + field + " " + e.Message, e);
                }
            }
            return row;
        }

        private static JSONNode ParseValue(string type, string value)
        {
            switch (type)
            {
                case "string": return value;
                case "int":
                    decimal integer = decimal.Parse(value, NumberStyles.Float, Invariant);
                    if (integer != decimal.Truncate(integer)) throw new FormatException("需要整数 " + value);
                    return checked((int)integer);
                case "float":
                    double n = double.Parse(value, NumberStyles.Float, Invariant);
                    if (double.IsNaN(n) || Math.Abs(n) > float.MaxValue) throw new FormatException("数值超出范围");
                    return n;
                case "vector3":
                    string[] components = value.Split(',');
                    if (components.Length != 3) throw new FormatException("需要三维坐标");
                    var vector = new JSONObject();
                    for (int i = 0; i < 3; i++) vector["xyz"[i].ToString()] = ParseValue("float", components[i]);
                    return vector;
                case Lines:
                case IntList:
                    var items = new JSONArray();
                    if (value.Length != 0)
                        foreach (string part in value.Split(type == Lines ? '|' : ','))
                            items.Add(ParseValue(type == Lines ? "string" : "int", part));
                    return items;
                default: throw new InvalidDataException("不支持的列类型 " + type);
            }
        }

        private static string CellText(string type, JSONNode node)
        {
            switch (type)
            {
                case Lines: return string.Join("|", node.Children.Select(c => c.Value));
                case IntList: return string.Join(",", node.Children.Select(c => c.Value));
                case "vector3": return string.Join(",", new[] { node["x"].Value, node["y"].Value, node["z"].Value });
                default: return node.Value;
            }
        }

        // The preview is detached from source rows. Refuse insertions/reordering and only patch edited cells.
        internal JSONArray StageChanges(JSONNode candidate, bool write, CancellationToken cancel = default)
        {
            var changes = new JSONArray();
            foreach (var table in books)
            {
                var original = Tables[table.Key];
                var next = candidate[table.Key];
                if (next.Count != original.Count) throw new InvalidDataException(table.Key + " 数据行数不匹配");
                int i = 0;
                foreach (var book in table.Value)
                {
                    cancel.ThrowIfCancellationRequested();
                    int start = i;
                    bool dirty = false;
                    foreach (var line in book.Rows)
                    {
                        var a = original[i];
                        var b = next[i++];
                        if (a["id"].Value != b["id"].Value) throw new InvalidDataException(book.PathName + " 主键不匹配");
                        foreach (string field in book.Fields)
                        {
                            if (a[field].ToString() == b[field].ToString()) continue;
                            var diff = new JSONObject();
                            diff["table"] = table.Key;
                            diff["id"] = b["id"];
                            diff["field"] = field;
                            diff["before"] = a[field];
                            diff["after"] = b[field];
                            changes.Add(diff);
                            string type = book.TypeOf(field);
                            string cell = CellText(type, b[field]);
                            if (ParseValue(type, cell).ToString() != b[field].ToString())
                                throw new InvalidDataException(book.PathName + " 无法转换字段 " + field);
                            if (write) book.Set(line, field, cell);
                            dirty = true;
                        }
                    }
                    if (!dirty || !write) continue;
                    byte[] updated = book.Save();
                    var check = new EditorWorkbook(book.PathName, updated);
                    if (check.Rows.Count != book.Rows.Count) throw new InvalidDataException(book.PathName + " 行数改变");
                    foreach (var line in check.Rows)
                        if (ParseRow(check, line).ToString() != next[start++].ToString())
                            throw new InvalidDataException(book.PathName + " 写表后回读不一致");
                    tx.Stage(book.PathName, updated);
                }
            }
            return changes;
        }

        internal void StageJson(JSONNode candidate)
        {
            foreach (var table in books)
            {
                string path = "Assets/ConfigJson/" + table.Key + ".json";
                var old = tx.Read(path);
                if (old != null)
                {
                    try
                    {
                        var current = JSON.Parse(ConfigTransaction.Utf8.GetString(old).TrimStart('\uFEFF'));
                        if (current != null && current.ToString() == candidate[table.Key].ToString()) continue;
                    }
                    catch (FormatException) { /* regenerate malformed output */ }
                }
                tx.StageText(path, candidate[table.Key].ToString(2) + "\n");
            }
        }
    }
}
