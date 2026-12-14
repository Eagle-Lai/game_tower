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
        public const int KindCount = 3;
        public const int GradeCount = 3;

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
                sprite = ResLoader.Instance.Load<Sprite>("UI_TowerIcon_" + TowerCodexItem.IconSuffix(type));
            image.sprite = sprite;
            image.enabled = sprite != null;
            image.color = Color.white;
            image.preserveAspect = true;
            return image.enabled;
        }

        // Shared by the codex and the live upgrade panel. Keep two decimals for ranges like 2.15.
        public static string AttributeKey(TowerConfig tower, int row)
        {
            if (row == 0) return tower.IsSlowAura ? "Slow" : "Damage";
            if (row == 1) return "Reach";
            return tower.IsSlowAura ? "Pulse" : "Interval";
        }

        public static string AttributeValue(TowerConfig tower, int row, Func<string,string> translate)
        {
            if (row == 0) return tower.IsSlowAura
                ? (tower.EffectValue*100).ToString("0.#") + "%" : tower.Power.ToString("0.##");
            string unit = row == 1 ? "{0} tiles" : "{0} s";
            string value = row == 1 ? tower.RadiusGrid.ToString("0.##") : tower.CooldownSec.ToString("0.00");
            return string.Format(translate(unit) ?? unit,value);
        }

        public static string Description(TowerConfig tower, Func<string, string> translate = null)
        {
            if (tower == null) return string.Empty;
            if (tower.IsSlowAura)
                return Text(translate, "Tower description: slow", "Slows enemies in range. Upgrade to strengthen the slow and widen coverage.");
            if (tower.IsAoe)
                return Text(translate, "Tower description: blast", "Area damage against groups. Upgrade to increase damage and reach.");
            return Text(translate, "Tower description: normal", "Fast single-target attacks. Upgrade to increase damage, range and attack speed.");
        }

        public static string UpgradeSummary(TowerConfig current, TowerConfig next, Func<string, string> translate = null)
        {
            if (current == null || next == null) return string.Empty;
            string heading = Format(translate, "Tower level upgrade: {0} → {1}", "Level {0} → {1}", current.Level, next.Level);
            string primary = current.IsSlowAura
                ? Format(translate, "Slow upgrade: {0:P0} → {1:P0}", "Slow {0:P0} → {1:P0}", current.EffectValue, next.EffectValue)
                : Format(translate, "Damage upgrade: {0:0.#} → {1:0.#} · DPS {2:0.#} → {3:0.#}",
                    "Damage {0:0.#} → {1:0.#} · DPS {2:0.#} → {3:0.#}", current.Power, next.Power, Dps(current), Dps(next));
            string range = Format(translate, "Range upgrade: {0:0.##} → {1:0.##}", "Range {0:0.##} → {1:0.##} tiles", current.RadiusGrid, next.RadiusGrid);
            string interval = current.IsSlowAura
                ? Format(translate, "Aura refresh upgrade: {0:0.00}s → {1:0.00}s", "Aura refresh {0:0.00}s → {1:0.00}s", current.CooldownSec, next.CooldownSec)
                : Format(translate, "Attack interval upgrade: {0:0.00}s → {1:0.00}s", "Attack interval {0:0.00}s → {1:0.00}s", current.CooldownSec, next.CooldownSec);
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
