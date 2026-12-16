using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using SimpleJSON;

namespace FTProject.EditorTools
{
    internal static class BalancePipeline
    {
        private const string Recipe = "Luban/BalanceDesign/balance_design.json";
        private const string Baseline = "Luban/BalanceDesign/editor_baseline.json";
        private static JSONNode Decode(byte[] bytes) => JSON.Parse(ConfigTransaction.Utf8.GetString(bytes).TrimStart('\uFEFF'));

        internal static Action Prepare(BalanceJob job, CancellationToken cancel, Action<string> log)
        {
            var tx = new ConfigTransaction(job.Root, job.Output);
            if (job.Command == "rollback")
            {
                if (string.IsNullOrWhiteSpace(job.Transaction)) throw new InvalidDataException("请先选择应用记录");
                string path = Path.GetFullPath(job.Transaction);
                if (Directory.Exists(path)) path = Path.Combine(path, "transaction.json");
                return () => tx.Rollback(path);
            }
            if (job.Command != "preview" && job.Command != "validate" && job.Command != "simulate" && job.Command != "apply")
                throw new InvalidOperationException("未知任务 " + job.Command);

            log("读取 __tables__.xlsx 和分关工作簿");
            var data = new EditorConfigTables(tx, cancel);
            if (LubanExporter.PrepareSchema(data, tx) != 0)
                throw new InvalidDataException("表头与当前生成代码不匹配，请先用菜单 3 导出配置表。");
            var recipe = JSON.Parse(job.Draft);
            var currentRecipe = Decode(tx.Required(Recipe));
            byte[] saved = tx.Read(Baseline);
            var baseline = saved == null ? null : Decode(saved);
            var originalRecipe = baseline == null ? currentRecipe : baseline["recipe"];
            var source = data.Tables.Clone();
            // Reconstruct the unscaled cells instead of compounding multipliers on every Apply.
            // An independently edited cell becomes the new source value.
            if (baseline != null)
            {
                if (baseline["version"].AsInt != 1 || !baseline["changes"].IsArray || !originalRecipe.IsObject)
                    throw new InvalidDataException("编辑器基准记录不完整 " + Baseline);
                foreach (var group in baseline["changes"].Children.GroupBy(c => c["table"].Value))
                {
                    var rows = source[group.Key].Children.ToDictionary(n => n["id"].Value);
                    foreach (var diff in group)
                    {
                        string field = diff["field"].Value;
                        if (rows.TryGetValue(diff["id"].Value, out var row) && row[field].ToString() == diff["after"].ToString())
                            row[field] = diff["before"].Clone();
                    }
                }
            }

            bool apply = job.Command == "apply";
            var profiles = recipe["profiles"].Children.ToList();
            var selected = profiles.SingleOrDefault(p => p["id"].Value == job.Profile);
            if (selected == null || string.IsNullOrWhiteSpace(job.Profile)) throw new InvalidDataException("缺少选中预设");
            var matrix = new JSONArray();
            var overlays = new JSONObject();
            var targets = new List<JSONNode> { selected };
            if (job.Command == "simulate" && job.AllProfiles)
                targets.AddRange(profiles.Where(p => p["id"].Value != job.Profile && IsBuiltin(p["id"].Value)));
            foreach (var profile in targets)
            {
                cancel.ThrowIfCancellationRequested();
                string id = profile["id"].Value;
                log("生成候选 " + id);
                var plan = new BalancePlan(source.Clone(), originalRecipe, recipe, profile, cancel).Resolve();
                var tables = plan["tables"];
                new cfg.Tables(name => tables[name]);
                var validation = new JSONObject();
                validation["passed"] = true;
                validation["levels"] = plan["levels"].Count;
                validation["waves"] = plan["waves"].Count;
                validation["tables"] = tables.Count;
                if (id == job.Profile)
                {
                    var changes = data.StageChanges(tables, apply, cancel);
                    log("候选包含 " + changes.Count + " 处字段变更");
                    var preview = new JSONObject();
                    preview["waves"] = plan["waves"];
                    preview["levels"] = plan["levels"];
                    preview["validation"] = validation;
                    preview["changes"] = changes;
                    Save(job, "validation.json", validation);
                    Save(job, "resolved-plan.json", plan);
                    Save(job, "preview.json", preview);
                    Save(job, "waves.json", plan["waves"]);
                    Save(job, "levels.json", plan["levels"]);
                    Reports(job, preview);
                    if (apply)
                    {
                        var next = new JSONObject();
                        next["version"] = 1;
                        next["recipe"] = originalRecipe;
                        next["changes"] = BaselineChanges(source, tables);
                        tx.StageText(Baseline, next.ToString());
                        tx.StageText(Recipe, recipe.ToString(2) + "\n");
                        data.StageJson(tables);
                        log("准备提交，备份记录 " + tx.Journal);
                        return () => tx.Commit(() =>
                        {
                            foreach (var entry in tables)
                            {
                                string path = Path.Combine(job.Root, "Assets/ConfigJson", entry.Key + ".json");
                                if (JSON.Parse(File.ReadAllText(path)).ToString() != entry.Value.ToString())
                                    throw new InvalidDataException("正式配置回读不一致 " + path);
                            }
                        });
                    }
                }
                if (job.Command == "simulate")
                {
                    overlays[id] = plan["waves"];
                    foreach (var level in plan["levels"].Children)
                    {
                        if (!job.AllProfiles && level["levelId"].AsInt != job.Level) continue;
                        cancel.ThrowIfCancellationRequested();
                        matrix.Add(BalanceForecast.Run(job, plan, level, cancel));
                    }
                }
            }
            if (job.Command == "simulate")
            {
                Save(job, "simulation.json", matrix);
                Save(job, "profiles.json", overlays);
                log("离线估算完成，共 " + matrix.Count + " 项，未进入游戏。");
            }
            return null;
        }

        private static bool IsBuiltin(string id) => id.Length == 3 && id.StartsWith("D0", StringComparison.Ordinal) &&
            id[2] >= '1' && id[2] <= '8';

        private static JSONArray BaselineChanges(JSONNode original, JSONNode current)
        {
            var changes = new JSONArray();
            foreach (var table in original)
            {
                var rows = current[table.Key];
                for (int i = 0; i < table.Value.Count; i++)
                {
                    var a = table.Value[i];
                    var b = rows[i];
                    foreach (var field in a)
                    {
                        if (field.Value.ToString() == b[field.Key].ToString()) continue;
                        var diff = new JSONObject();
                        diff["table"] = table.Key;
                        diff["id"] = a["id"];
                        diff["field"] = field.Key;
                        diff["before"] = field.Value;
                        diff["after"] = b[field.Key];
                        changes.Add(diff);
                    }
                }
            }
            return changes;
        }

        private static void Save(BalanceJob job, string file, JSONNode data) =>
            File.WriteAllText(Path.Combine(job.Output, file), data.ToString(), ConfigTransaction.Utf8);

        private static void Reports(BalanceJob job, JSONNode preview)
        {
            string[] columns = { "levelId", "waveOrdinal", "count", "actualEhp", "spawnIntervalMs", "killGold", "rewardGold", "plannedSpawnSpanMs" };
            var csv = new StringBuilder().AppendLine(string.Join(",", columns));
            foreach (var w in preview["waves"].Children) csv.AppendLine(string.Join(",", columns.Select(k => w[k].Value)));
            File.WriteAllText(Path.Combine(job.Output, "waves.csv"), csv.ToString(), ConfigTransaction.Utf8);
            string report = "# 数值候选 " + job.Profile + "\n\n" + preview["levels"].Count + " 关，" +
                preview["waves"].Count + " 波，" + preview["changes"].Count + " 处字段差异。\n\n" +
                "数据基于当前分关工作簿和草稿。waves.csv 列出波次，preview.json 包含逐项差异。\n\n" +
                (job.Command == "simulate" ? "simulation.json 为按固定步长计算的火力估算，未运行真实战斗。策略 " +
                    job.Strategy + "，步长 " + job.Step.ToString("R", CultureInfo.InvariantCulture) + "，种子 " + job.Seed + "。\n" : "");
            File.WriteAllText(Path.Combine(job.Output, "report.md"), report, ConfigTransaction.Utf8);
        }
    }
}
