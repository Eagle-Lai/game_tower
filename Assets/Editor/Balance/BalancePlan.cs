using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using SimpleJSON;

namespace FTProject.EditorTools
{
    // The shipped workbooks are newer than the historical recipe. Apply only explicit deltas.
    internal sealed class BalancePlan
    {
        private readonly JSONNode tables, original, draft, profile, anchor;
        private readonly CancellationToken cancel;
        private readonly List<JSONNode> edits = new List<JSONNode>();
        private readonly Dictionary<int, JSONNode> enemies, lists, rounds, maps;
        private readonly HashSet<int> usedVariants = new HashSet<int>();
        private readonly JSONObject plan = new JSONObject();
        private static readonly string[] Scopes = { "global", "level", "range", "wave" };
        private static readonly string[] TowerFields = { "power", "CD", "radius", "prices", "effectValue", "canAttackAir",
            "searchIntervalMs", "airDamageScale", "preferAir", "minRadius", "coneDegrees", "delayMs", "sellPrice" };
        private static readonly string[] WaveFields = { "targetEhp", "rewardGold", "count", "spawnIntervalMs", "speedMultiplier" };
        private static readonly string[] FormulaFields = { "initialGold", "goldPerLevel", "initialHp", "autoNextRoundDelayMs",
            "autoStartRoundDelayMs", "baseEhpPerUnit", "levelEhpGrowth", "waveLinear", "waveQuadratic",
            "spawnBaseMs", "spawnWaveReductionMs", "spawnLevelReductionMs", "minSpawnMs", "maxSpawnMs",
            "speedLevelGrowth", "speedWaveGrowth", "countOffset", "countLevelCoefficient", "countWaveCoefficient",
            "rewardBase", "rewardWaveBlock", "rewardBlockIncrement", "finalMultiplier" };

        internal BalancePlan(JSONNode tables, JSONNode original, JSONNode draft, JSONNode profile, CancellationToken token)
        {
            this.tables = tables;
            this.original = original;
            this.draft = draft;
            this.profile = profile;
            cancel = token;
            anchor = original["profiles"].Children.Single(p => p["id"].Value == original["selectedProfileId"].Value);
            enemies = Index("tbenemydata");
            lists = Index("tbenemylist");
            rounds = Index("tbrounddata");
            maps = Index("tblevelmap");
        }

        private Dictionary<int, JSONNode> Index(string name) => tables[name].Children.ToDictionary(n => n["id"].AsInt);
        private static int Integer(double n, int min, int max = int.MaxValue)
        {
            if (double.IsNaN(n) || n < min || n > max || n != Math.Truncate(n))
                throw new InvalidDataException($"需要 {min} 到 {max} 的整数，当前值 {n}");
            return (int)n;
        }

        private static double Positive(double n)
        {
            if (n <= 0 || double.IsInfinity(n) || double.IsNaN(n)) throw new InvalidDataException("需要有限正数");
            return n;
        }

        private double Ratio(string field) => Positive(profile[field].AsDouble) / Positive(anchor[field].AsDouble);
        private double Delta(string key) => draft["formula"][key].AsDouble - original["formula"][key].AsDouble;
        private static int Scope(JSONNode n) => Array.IndexOf(Scopes, n["scope"].Value);

        private void ReadOverrides()
        {
            foreach (var field in new[] { "roles", "maps", "unlockSchedule", "rating", "referencePolicy", "levelsPerTier" })
                if (draft[field].ToString() != original[field].ToString())
                    throw new InvalidDataException("当前工作簿不支持由历史生成参数重建 " + field + "，请改用具体字段覆盖。");
            foreach (var p in draft["formula"])
                if (p.Value.ToString() != original["formula"][p.Key].ToString() && !FormulaFields.Contains(p.Key))
                    throw new InvalidDataException("未支持的历史公式 " + p.Key);
            if (!draft["overrides"].IsArray) throw new InvalidDataException("overrides 必须是数组");
            var applied = original["overrides"].Children.ToDictionary(n => n["id"].Value);
            foreach (var n in draft["overrides"].Children.OrderBy(Scope))
            {
                string id = n["id"].Value, target = n["target"].Value, field = n["field"].Value;
                if (n.HasKey("profileId") && n["profileId"].Value != profile["id"].Value) continue;
                if (applied.TryGetValue(id, out var old) && old.ToString() == n.ToString()) continue;
                int scope = Scope(n);
                if (scope < 0 || (target != "wave" && scope > 1))
                    throw new InvalidDataException(id + " 关卡、地图或塔只支持整关或全战役");
                if (scope > 0) Integer(n["levelId"].AsDouble, 1, draft["campaignLevelCount"].AsInt);
                if (scope == 3) Integer(n["waveOrdinal"].AsDouble, 1, draft["wavesPerLevel"].AsInt);
                if (scope == 2)
                {
                    int begin = Integer(n["waveStart"].AsDouble, 1, draft["wavesPerLevel"].AsInt);
                    Integer(n["waveEnd"].AsDouble, begin, draft["wavesPerLevel"].AsInt);
                }
                if (target == "map" && field == "cells" && n["value"].IsArray && n["mode"].Value == "replace")
                { edits.Add(n); continue; }
                if (!n["value"].IsNumber || (n["mode"].Value != "replace" && n["mode"].Value != "multiply"))
                    throw new InvalidDataException(id + " 操作或数值无效");
                if (!(target == "wave" && WaveFields.Contains(field) ||
                      target == "level" && (field == "initialGold" || field == "initialHp") ||
                      target == "tower" && TowerFields.Contains(field) ||
                      target == "rating" && field == "parCombatTimeMs"))
                    throw new InvalidDataException("未知覆盖字段 " + target + "." + field);
                if (target == "tower") Integer(n["targetId"].AsDouble, 1, 18);
                edits.Add(n);
            }
        }

        private Dictionary<string, JSONNode> Overrides(string target, int level, int wave = 0, int tower = 0)
        {
            var winners = new Dictionary<string, JSONNode>();
            foreach (var n in edits)
            {
                if (n["target"].Value != target || tower != 0 && n["targetId"].AsInt != tower) continue;
                int scope = Scope(n);
                if (scope > 0 && n["levelId"].AsInt != level) continue;
                if (scope == 3 && n["waveOrdinal"].AsInt != wave) continue;
                if (scope == 2 && (wave < n["waveStart"].AsInt || wave > n["waveEnd"].AsInt)) continue;
                winners[n["field"].Value] = n;
            }
            return winners;
        }

        private static double Edit(Dictionary<string, JSONNode> overrides, string key, double value)
        {
            if (!overrides.TryGetValue(key, out var n)) return value;
            return n["mode"].Value == "multiply" ? value * n["value"].AsDouble : n["value"].AsDouble;
        }

        private void ApplyDefaults(string section, string table, int divisor)
        {
            var old = original[section].Children.ToDictionary(n => n["id"].AsInt);
            foreach (var entry in draft[section].Children)
            {
                int id = entry["id"].AsInt;
                old.TryGetValue(id, out var prior);
                foreach (var pair in entry)
                {
                    if (pair.Key == "id" || (prior != null && prior[pair.Key].ToString() == pair.Value.ToString())) continue;
                    if (section == "towerValues" && !TowerFields.Contains(pair.Key) || pair.Key == "levelId")
                        throw new InvalidDataException("不支持修改 " + section + "." + pair.Key);
                    bool found = false;
                    foreach (var row in tables[table].Children.Where(r => r["id"].AsInt % divisor == id))
                    {
                        if (!row.HasKey(pair.Key)) throw new InvalidDataException("缺少字段 " + pair.Key);
                        row[pair.Key] = pair.Value.Clone();
                        found = true;
                    }
                    if (!found) throw new InvalidDataException(section + " 没有对应的分关记录 " + id);
                }
            }
        }

        internal JSONNode Resolve()
        {
            ReadOverrides();
            ApplyDefaults("towerValues", "tbtowerinfo", 1000);
            ApplyDefaults("bulletValues", "tbbulletdata", 100);
            var scenes = Index("tbsceneinfo");
            var rules = Index("tblevelrules");
            if (scenes.Count != draft["campaignLevelCount"].AsInt) throw new InvalidDataException("配方与工作簿关卡数不同");
            plan["profileId"] = profile["id"];
            plan["recipe"] = draft;
            plan["tables"] = tables;
            plan["wavesPerLevel"] = draft["wavesPerLevel"];
            plan["levels"] = new JSONArray();
            plan["waves"] = new JSONArray();
            plan["capacityEconomy"] = new JSONArray();
            string hash = ConfigTransaction.Hash(ConfigTransaction.Utf8.GetBytes(draft.ToString() + profile["id"].Value + tables.ToString()));
            plan["planHash"] = hash;
            foreach (var pair in scenes)
            {
                cancel.ThrowIfCancellationRequested();
                int id = pair.Key;
                JSONNode scene = pair.Value, rule = rules[id], map = maps[scene["mapId"].AsInt];
                var level = Overrides("level", id);
                scene["initialHp"] = Integer(Edit(level, "initialHp", scene["initialHp"].AsDouble + Delta("initialHp")), 1);
                scene["initialGold"] = Integer(Edit(level, "initialGold", Math.Round((scene["initialGold"].AsDouble +
                    Delta("initialGold") + (id - 1) * Delta("goldPerLevel")) * Ratio("goldMultiplier"))), 0);
                foreach (string time in new[] { "autoStartRoundDelayMs", "autoNextRoundDelayMs" })
                    rule[time] = Integer(rule[time].AsDouble + Delta(time), 0);
                var def = draft["mapDefinitions"].Children.FirstOrDefault(m => m["levelId"].AsInt == id);
                var previous = original["mapDefinitions"].Children.FirstOrDefault(m => m["levelId"].AsInt == id);
                if (def != null && (previous == null || def.ToString() != previous.ToString()))
                {
                    map["cells"] = def["cells"].Clone();
                    if (def.HasKey("desc")) map["desc"] = def["desc"];
                }
                if (Overrides("map", id).TryGetValue("cells", out var cells)) map["cells"] = cells["value"].Clone();
                var path = BalanceForecast.Route(map);
                var towers = tables["tbtowerinfo"].Children.Where(t => t["levelId"].AsInt == id).ToList();
                foreach (var tower in towers)
                {
                    var changes = Overrides("tower", id, tower: tower["id"].AsInt % 1000);
                    foreach (var change in changes)
                        tower[change.Key] = Edit(changes, change.Key, tower[change.Key].AsDouble);
                    if (tower["prices"].AsDouble <= 0 || tower["power"].AsDouble < 0 || tower["CD"].AsDouble <= 0 ||
                        tower["radius"].AsDouble <= 0 || tower["minRadius"].AsDouble < 0 || tower["minRadius"].AsDouble >= tower["radius"].AsDouble)
                        throw new InvalidDataException("塔的射程、价格、伤害或间隔无效 " + tower["id"]);
                    Integer(tower["canAttackAir"].AsDouble, 0, 1);
                }
                if (scene["RoundList"].Count != draft["wavesPerLevel"].AsInt) throw new InvalidDataException("波数不一致 L" + id);
                var summary = new JSONObject();
                summary["levelId"] = id;
                summary["planHash"] = hash;
                var rating = draft["overrides"].Children.LastOrDefault(n => n["target"].Value == "rating" && n["levelId"].AsInt == id);
                if (rating != null) summary["parCombatTimeMs"] = rating["value"];
                summary["calibrationStatus"] = "历史参考，未实测";
                plan["levels"].Add(summary);
                double income = scene["initialGold"].AsDouble;
                int ordinal = 0;
                foreach (var rid in scene["RoundList"].Children)
                {
                    cancel.ThrowIfCancellationRequested();
                    var wave = Wave(id, ++ordinal, rounds[rid.AsInt]);
                    plan["waves"].Add(wave);
                    if (ordinal < scene["RoundList"].Count) income += wave["rewardGold"].AsDouble + wave["killGold"].AsDouble;
                }
                var audit = new JSONObject();
                int available = map["cells"].Children.Sum(c => c.Value.Count(ch => ch == '.'));
                audit["levelId"] = id;
                audit["buildableCells"] = available;
                audit["capacity"] = available - path.Count(pos => map["cells"][pos / map["cols"].AsInt].Value[pos % map["cols"].AsInt] == '.');
                audit["pathLength"] = path.Count - 1;
                audit["mixedLevelOneCost"] = towers.Where(t => t["level"].AsInt == 1).Average(t => t["prices"].AsDouble);
                audit["perfectIncomeBeforeFinalWave"] = income;
                plan["capacityEconomy"].Add(audit);
            }
            return plan;
        }

        private JSONNode Wave(int level, int wave, JSONNode round)
        {
            string label = $"L{level} W{wave}";
            if (round["EnemyIndexs"].Count != 1) throw new InvalidDataException(label + " 必须对应一个出怪列表");
            var list = lists[round["EnemyIndexs"][0].AsInt];
            var ids = list["EnemyIndexs"].Children.Select(n => n.AsInt).ToArray();
            if (ids.Length == 0) throw new InvalidDataException(label + " 出怪列表为空");
            foreach (int id in ids.Distinct())
                if (!usedVariants.Add(id) || enemies[id]["levelId"].AsInt != level)
                    throw new InvalidDataException(label + " 跨波或跨关共享变体 " + id + "，无法单独调节");
            var edits = Overrides("wave", level, wave);
            int count = Integer(Edit(edits, "count", ids.Length + Delta("countOffset") +
                level * Delta("countLevelCoefficient") + wave * Delta("countWaveCoefficient")), 1, 32767);
            if (count != ids.Length)
            {
                var next = new JSONArray();
                for (int i = 0; i < count; i++) next.Add(ids[(int)((long)i * ids.Length / count)]);
                list["EnemyIndexs"] = next;
                ids = next.Children.Select(n => n.AsInt).ToArray();
            }
            int l = level - 1, w = wave - 1;
            double Speed(JSONNode f) => Positive(1 + l * f["speedLevelGrowth"].AsDouble + w * f["speedWaveGrowth"].AsDouble);
            double Health(JSONNode f) => Positive(f["baseEhpPerUnit"].AsDouble) *
                Positive(1 + l * f["levelEhpGrowth"].AsDouble) *
                Positive(1 + w * f["waveLinear"].AsDouble + w * w * f["waveQuadratic"].AsDouble) *
                (wave == draft["wavesPerLevel"].AsInt ? Positive(f["finalMultiplier"].AsDouble) : 1);
            double Reward(JSONNode f) => f["rewardBase"].AsDouble +
                Math.Floor(w / Positive(f["rewardWaveBlock"].AsDouble)) * f["rewardBlockIncrement"].AsDouble;

            var f0 = original["formula"];
            var f1 = draft["formula"];
            double gap = list["enemyInterval"].AsDouble + Delta("spawnBaseMs") -
                         w * Delta("spawnWaveReductionMs") - l * Delta("spawnLevelReductionMs");
            if (Delta("minSpawnMs") != 0 || Delta("maxSpawnMs") != 0)
                gap = Math.Max(Positive(f1["minSpawnMs"].AsDouble), Math.Min(Positive(f1["maxSpawnMs"].AsDouble), gap));
            double interval = Edit(edits, "spawnIntervalMs", Math.Round(gap * Ratio("gapMultiplier")));
            list["enemyInterval"] = Integer(interval, 1);
            double reward = round["rewardGold"].AsDouble + (Reward(f1) - Reward(f0));
            round["rewardGold"] = Integer(Edit(edits, "rewardGold", Math.Round(reward * Ratio("goldMultiplier"))), 0);

            var groups = ids.GroupBy(i => i).ToList();
            double Ehp(JSONNode e) => Positive(e["hp"].AsDouble) / Positive(1 - e["armor"].AsDouble);
            double baseEhp = groups.Sum(g => Ehp(enemies[g.Key]) * g.Count());
            double target = Positive(Edit(edits, "targetEhp", baseEhp * Ratio("ehpMultiplier") * (Health(f1) / Health(f0))));
            double hpFactor = target / baseEhp;
            double speed = Positive(Edit(edits, "speedMultiplier", Ratio("speedMultiplier") * (Speed(f1) / Speed(f0))));
            var result = new JSONObject();
            result["levelId"] = level;
            result["waveOrdinal"] = wave;
            result["count"] = count;
            result["rewardGold"] = round["rewardGold"];
            result["spawnIntervalMs"] = interval;
            result["plannedSpawnSpanMs"] = interval * (count - 1);
            result["targetEhp"] = target;
            result["overrideSources"] = new JSONObject();
            foreach (var edit in edits) result["overrideSources"][edit.Key] = edit.Value;
            result["composition"] = new JSONArray();
            double actual = 0, gold = 0;
            int air = 0, heavy = 0, elite = 0, boss = 0;
            foreach (var group in groups)
            {
                var enemy = enemies[group.Key];
                if (hpFactor != 1) enemy["hp"] = Positive(Math.Round(enemy["hp"].AsDouble * hpFactor, 6));
                if (speed != 1) enemy["speed"] = Positive(Math.Round(enemy["speed"].AsDouble * speed, 6));
                if (Ratio("goldMultiplier") != 1) enemy["reward"] = Math.Round(enemy["reward"].AsDouble * Ratio("goldMultiplier"), 6);
                int amount = group.Count();
                actual += amount * Ehp(enemy);
                gold += amount * enemy["reward"].AsDouble;
                string desc = enemy["desc"].Value;
                string role = Regex.Match(desc, @"\brole=(\w+)").Groups[1].Value;
                string canonical = Regex.Match(desc, @"\bcanonical=(\d+)").Groups[1].Value;
                if (enemy["isFlying"].AsInt != 0) air += amount;
                if (role == "heavy") heavy += amount;
                if (role == "elite") elite += amount;
                if (role == "boss") boss += amount;
                var part = new JSONObject();
                part["role"] = role;
                part["canonicalEnemyId"] = canonical.Length == 0 ? enemy["name"].Value : canonical;
                part["variantId"] = group.Key;
                part["count"] = amount;
                part["hp"] = enemy["hp"];
                part["speed"] = enemy["speed"];
                part["isFlying"] = enemy["isFlying"];
                part["ehp"] = Ehp(enemy);
                result["composition"].Add(part);
            }
            result["actualEhp"] = actual;
            result["killGold"] = gold;
            result["flyingCount"] = air;
            result["heavyCount"] = heavy;
            result["eliteCount"] = elite;
            result["bossCount"] = boss;
            return result;
        }
    }
}
