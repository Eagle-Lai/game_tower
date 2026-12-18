using System;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>Player-facing tower art and text, shared by runtime UI and isolated previews.</summary>
    public static class TowerPresentation
    {
        // The first three slots keep the original Normal / Power / Retard order.
        // Each additional grade adds another row, independent of the active level's IDs.
        public const int KindCount = TowerRoster.Count;
        public const int GradeCount = TowerRoster.MaxGrade;

        // In the small build wheel the shared noun would crowd out the kind and price.
        public static string BuildLabel(string translated)
        {
            const string suffix = " Tower";
            return translated != null && translated.EndsWith(suffix, StringComparison.Ordinal)
                ? translated.Substring(0, translated.Length - suffix.Length) : translated ?? string.Empty;
        }

        public static Sprite Portrait(Sprite[] art, int type, int grade)
        {
            if (art == null || type < 1 || type > KindCount || grade < 1 || grade > GradeCount)
                return null;
            int index = (grade - 1) * KindCount + type - 1;
            return index < art.Length ? art[index] : null;
        }

        public static bool ShowPortrait(Image image, Sprite[] art, int type, int grade)
        {
            if (!image) return false;
            var sprite = Portrait(art, type, grade);
            if (!sprite && ResLoader.Instance.IsReady)
                sprite = ResLoader.Instance.Load<Sprite>(TowerRoster.Icon(type));
            image.sprite = sprite;
            image.enabled = sprite != null;
            image.color = Color.white;
            image.preserveAspect = true;
            return image.enabled;
        }

        // Shared by the codex and the live upgrade panel. Keep two decimals for ranges like 2.15.
        public static string AttributeKey(TowerConfig tower, int row)
        {
            if (row == 0) return tower.IsGlue ? "Slow" : "Damage";
            if (row == 1) return "Reach";
            return "Interval";
        }

        public static string AttributeValue(TowerConfig tower, int row, Func<string,string> translate)
        {
            if (row == 0) return tower.IsGlue
                ? (tower.EffectValue*100).ToString("0.#") + "%" : tower.Power.ToString("0.##");
            string unit = row == 1 ? "{0} tiles" : "{0} s";
            string value = row == 1 ? tower.RadiusGrid.ToString("0.##") : tower.CooldownSec.ToString("0.00");
            if (row == 1 && tower.Raw.MinRadius > 0) value = tower.Raw.MinRadius.ToString("0.#") + "–" + value;
            return string.Format(translate(unit) ?? unit,value);
        }

        public static string Description(TowerConfig tower, Func<string, string> translate = null)
        {
            if (tower == null) return string.Empty;
            string text = Text(translate, "Six " + tower.Attack, tower.Name);
            if (tower.Attack != AttackMode.Mortar) return text;
            var radii = new string[GradeCount];
            for (int i=0; i<GradeCount && tower!=null; i++)
            {
                radii[i] = Configs.GetBullet(tower.BulletId)?.AoeRadius.ToString("0.##");
                tower = Configs.GetNextLevel(tower);
            }
            return string.Format(text,string.Join("/",radii));
        }

        public static string UpgradeSummary(TowerConfig current, TowerConfig next, Func<string, string> translate = null)
        {
            if (current == null || next == null) return string.Empty;
            string heading = Format(translate, "Tower level upgrade: {0} → {1}", "Level {0} → {1}", current.Level, next.Level);
            string primary = current.IsGlue
                ? Format(translate, "Slow upgrade: {0:P0} → {1:P0}", "Slow {0:P0} → {1:P0}", current.EffectValue, next.EffectValue)
                : Format(translate, "Damage upgrade: {0:0.#} → {1:0.#} · DPS {2:0.#} → {3:0.#}",
                    "Damage {0:0.#} → {1:0.#} · DPS {2:0.#} → {3:0.#}", current.Power, next.Power, Dps(current), Dps(next));
            string range = Format(translate, "Range upgrade: {0:0.##} → {1:0.##}", "Range {0:0.##} → {1:0.##} tiles", current.RadiusGrid, next.RadiusGrid);
            string interval = Format(translate, "Attack interval upgrade: {0:0.00}s → {1:0.00}s", "Attack interval {0:0.00}s → {1:0.00}s", current.CooldownSec, next.CooldownSec);
            return heading + "\n" + primary + "\n" + range + "\n" + interval;
        }

        private static float Dps(TowerConfig tower)
        { return tower.CooldownSec > 0 ? tower.Power / tower.CooldownSec : 0; }
        private static string Text(Func<string, string> translate, string key, string fallback)
        {
            string value = translate != null ? translate(key) : Localization.Get(key);
            return string.IsNullOrEmpty(value) || value == key ? fallback : value;
        }
        private static string Format(Func<string, string> translate, string key, string fallback, params object[] args)
        { return string.Format(Text(translate, key, fallback), args); }
    }
}
