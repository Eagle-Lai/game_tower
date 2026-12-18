using System;
using System.Linq;
using FTProject;
using Newtonsoft.Json.Linq;

namespace Songfeng
{
    public sealed class TowerRule
    {
        public string id, name, rule;
    }

    public sealed partial class Catalog
    {
        // 基础表的关卡 1 是远征采用的基准，不能随经典战役上次选择的关卡变化。
        const int BaseLevel = 1;
        readonly Level[,] levels = new Level[TowerRoster.Count, TowerRoster.MaxGrade];

        public Level Stats(string kind, int grade = 1) =>
            levels[TowerRoster.FromCode(kind).Slot(), grade - 1];

        void ReadTowers(string towerJson, string bulletJson)
        {
            var rules = towerRules.ToDictionary(r => r.id);
            var bullets = JArray.Parse(bulletJson).Where(row => (int)row["levelId"] == BaseLevel)
                .ToDictionary(row => (int)row["id"]);
            foreach (var row in JArray.Parse(towerJson))
            {
                if ((int)row["levelId"] != BaseLevel) continue;
                int type = (int)row["type"], grade = (int)row["level"];
                var mode = (AttackMode)(int)row["attackMode"];
                if (type < 1 || type > TowerRoster.Count || type != (int)mode ||
                    grade < 1 || grade > TowerRoster.MaxGrade)
                    throw new FormatException($"E-TABLE tower {type}/{grade}");
                string kind = TowerRoster.Code(mode);
                var text = rules[kind];
                var bullet = bullets[(int)row["bulletId"]];
                var level = new Level
                {
                    id = kind + ".L" + grade, tower = kind, grade = grade,
                    name = text.name, rule = text.rule, model = TowerRoster.Model(type, grade),
                    preferAir = (int)row["preferAir"] != 0,
                    cost = (int)row["prices"], damage = (double)row["power"],
                    intervalSeconds = (double)row["CD"] / 1000,
                    radiusCells = (double)row["radius"], inner = (double)row["minRadius"],
                    delay = (double)row["delayMs"] / 1000
                };
                switch (mode)
                {
                    case AttackMode.Missile: level.special = (double)bullet["speed"]; break;
                    case AttackMode.Glue: level.special = (double)row["effectValue"] * 100; break;
                    case AttackMode.Flame: level.special = (double)row["coneDegrees"]; break;
                    case AttackMode.Mortar: level.special = (double)bullet["aoeRadius"]; break;
                }
                if (Stats(kind, grade) != null || level.cost <= 0 || level.intervalSeconds <= 0 ||
                    level.radiusCells <= 0 || level.damage < 0 || (string)row["resName"] != TowerRoster.Resource(type, grade))
                    throw new FormatException("E-TABLE " + level.id);
                levels[mode.Slot(), grade - 1] = level;
            }
            foreach (var kind in Kinds)
                for (int grade = 1; grade <= TowerRoster.MaxGrade; grade++)
                    if (Stats(kind, grade) == null) throw new FormatException($"E-TABLE {kind}.L{grade}");
        }
    }
}
