using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using SimpleJSON;

namespace FTProject.EditorTools
{
    // Offline estimate only. Use the isolated PlayMode replay for the real combat and economy.
    internal static class BalanceForecast
    {
        internal static List<int> Route(JSONNode map)
        {
            int cols = map["cols"].AsInt, rows = map["rows"].AsInt;
            var lines = map["cells"].Children.Select(n => n.Value).ToArray();
            if (cols < 1 || rows < 1 || rows != lines.Length || lines.Any(l => l.Length != cols))
                throw new InvalidDataException("地图行列不匹配 " + map["id"]);
            if (map["airSpawnRow"].AsInt >= rows || map["airSpawnCol"].AsInt >= cols)
                throw new InvalidDataException("空中出生点越界，地图 " + map["id"]);
            string grid = string.Concat(lines);
            if (grid.Any(c => ".#XPSE".IndexOf(c) < 0) || grid.Count(c => c == 'S') != 1 || grid.Count(c => c == 'E') != 1)
                throw new InvalidDataException("地图字符或起终点无效 " + map["id"]);
            int start = grid.IndexOf('S'), end = grid.IndexOf('E');
            var parent = Enumerable.Repeat(-1, grid.Length).ToArray();
            var queue = new Queue<int>();
            queue.Enqueue(start);
            parent[start] = start;
            while (queue.Count != 0)
            {
                int p = queue.Dequeue();
                if (p == end)
                {
                    var route = new List<int>();
                    for (int i = end; i != start; i = parent[i]) route.Add(i);
                    route.Add(start);
                    route.Reverse();
                    return route;
                }
                foreach (int next in new[] { p - cols, p + cols, p - 1, p + 1 })
                {
                    if (next < 0 || next >= grid.Length || parent[next] >= 0 ||
                        Math.Abs(p % cols - next % cols) + Math.Abs(p / cols - next / cols) != 1 ||
                        grid[next] == '#' || grid[next] == 'X') continue;
                    parent[next] = p;
                    queue.Enqueue(next);
                }
            }
            throw new InvalidDataException("起点和终点不连通，地图 " + map["id"]);
        }

        private sealed class Position
        {
            internal int Cell, Coverage, Segments;
            internal JSONNode Tower;
        }

        internal static JSONNode Run(BalanceJob job, JSONNode plan, JSONNode level, CancellationToken cancel)
        {
            var tables = plan["tables"];
            int id = level["levelId"].AsInt;
            var scene = tables["tbsceneinfo"].Children.Single(s => s["id"].AsInt == id);
            var map = tables["tblevelmap"].Children.Single(m => m["id"].AsInt == scene["mapId"].AsInt);
            var path = Route(map);
            string cells = string.Concat(map["cells"].Children.Select(n => n.Value));
            int width = map["cols"].AsInt;
            var random = new Random(unchecked(job.Seed + id));
            var points = new List<Position>();
            var towers = tables["tbtowerinfo"].Children.Where(t => t["levelId"].AsInt == id && t["level"].AsInt == 1 &&
                t["power"].AsInt > 0 && (job.Strategy == "mixed" || t["type"].AsInt == (job.Strategy == "normal" ? 1 : 2))).ToList();
            foreach (var tower in towers)
            {
                for (int cell = 0; cell < cells.Length; cell++)
                {
                    if (cells[cell] != '.' || path.Contains(cell)) continue;
                    var point = new Position { Cell = cell, Tower = tower };
                    bool previous = false;
                    foreach (int p in path)
                    {
                        int x = cell % width - p % width, y = cell / width - p / width;
                        double distance = Math.Sqrt(x * x + y * y);
                        bool inside = distance <= tower["radius"].AsDouble && distance >= tower["minRadius"].AsDouble;
                        if (inside) point.Coverage++;
                        if (inside && !previous) point.Segments++;
                        previous = inside;
                    }
                    if (point.Coverage > 0) points.Add(point);
                }
            }
            points = points.OrderByDescending(p => p.Coverage).ThenBy(_ => random.Next()).ToList();
            double balance = scene["initialGold"].AsDouble, spent = 0;
            var built = new List<Position>();
            var result = new JSONObject();
            result["profileId"] = plan["profileId"];
            result["levelId"] = id;
            result["planHash"] = level["planHash"];
            result["strategy"] = job.Strategy;
            result["stepSeconds"] = job.Step;
            result["seed"] = job.Seed;
            result["method"] = "一级塔沿最短路布防的火力估算，未模拟升级、控制和实际索敌。";
            result["waves"] = new JSONArray();
            foreach (var wave in plan["waves"].Children.Where(w => w["levelId"].AsInt == id))
            {
                cancel.ThrowIfCancellationRequested();
                while (points.Count > 0)
                {
                    var chosen = points.FirstOrDefault(p => p.Tower["prices"].AsDouble <= balance);
                    if (chosen == null) break;
                    balance -= chosen.Tower["prices"].AsDouble;
                    spent += chosen.Tower["prices"].AsDouble;
                    built.Add(chosen);
                    points.RemoveAll(p => p.Cell == chosen.Cell);
                }
                double speed = wave["composition"].Children.Sum(p => p["count"].AsInt * p["speed"].AsDouble) / wave["count"].AsInt;
                double span = wave["plannedSpawnSpanMs"].AsDouble / 1000;
                double duration = span + (path.Count - 1) / Math.Max(.01, speed);
                double air = wave["flyingCount"].AsDouble / wave["count"].AsInt;
                double damage = 0;
                foreach (var point in built)
                {
                    var t = point.Tower;
                    double uptime = Math.Min(duration, span + point.Coverage / Math.Max(.01, speed));
                    double cadence = Math.Ceiling(t["CD"].AsDouble / 1000 / job.Step) * job.Step;
                    damage += Math.Ceiling(uptime / cadence) * t["power"].AsDouble *
                              (1 - air + air * t["canAttackAir"].AsInt * t["airDamageScale"].AsDouble);
                }
                double ratio = Math.Min(1, damage / wave["actualEhp"].AsDouble);
                balance += ratio * wave["killGold"].AsDouble + (ratio >= 1 ? wave["rewardGold"].AsDouble : 0);
                var item = new JSONObject();
                item["waveOrdinal"] = wave["waveOrdinal"];
                item["estimatedDamageRatio"] = ratio;
                item["balance"] = Math.Round(balance, 2);
                item["combatElapsedMs"] = Math.Round(1000 * Math.Ceiling(duration / job.Step) * job.Step);
                item["towerCount"] = built.Count;
                item["spent"] = spent;
                item["pathLength"] = path.Count - 1;
                item["occupancy"] = built.Count / (double)Math.Max(1, cells.Count(c => c == '.'));
                item["repeatedCoverageTowers"] = built.Count(p => p.Segments > 1);
                result["waves"].Add(item);
            }
            return result;
        }
    }
}
