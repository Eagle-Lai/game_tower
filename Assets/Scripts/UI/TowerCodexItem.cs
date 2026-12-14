using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>One of three side-by-side cards. The same template compares grades or tower types.</summary>
    public sealed class TowerCodexItem : MonoBehaviour
    {
        [SerializeField] private Sprite[] portraits;
        public void ConfigurePortraits(Sprite[] sprites) => portraits = sprites;

        public bool ApplyPortrait(int type, int grade = 1) =>
            TowerPresentation.ShowPortrait(transform.Find("Body/Icon").GetComponent<Image>(), portraits, type, grade);

        public static string IconSuffix(int type)
        {
            switch(type)
            {
                case 2: return "Power";
                case 3: return "Retard";
                default: return "Normal";
            }
        }

        public void Show(TowerConfig tower, bool compare, Func<string,string> translate)
        {
            string Tr(string key) => translate(key) ?? key;
            var body = transform.Find("Body");
            void Label(string path, string value)
            {
                var text = body.Find(path).GetComponent<TMP_Text>();
                text.text = value;
                if (Application.isPlaying) LanguageManager.ApplyFont(text);
            }

            ApplyPortrait(tower.Type,tower.Level);
            Label("TypeName",compare ? Tr(tower.Name) : string.Format(Tr("Lv. {0}"),tower.Level));
            string[] rows = { "DpsRow", "RangeRow", "SpeedRow" };
            for (int i = 0; i < rows.Length; i++)
            {
                Label(rows[i],Tr(TowerPresentation.AttributeKey(tower,i)));
                Label(rows[i]+"Value",TowerPresentation.AttributeValue(tower,i,Tr));
            }
            Label("PriceRow",tower.Prices.ToString());
        }
    }
}
