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
        TowerConfig _shown;

        internal void EnablePreview(Action<TowerConfig> open)
        {
            var face = transform.Find("Body/CardBg").GetComponent<Image>();
            face.raycastTarget = true;
            var button = gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.ColorTint;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => { if (_shown != null) open(_shown); });

            var badge = new GameObject("Play",typeof(RectTransform),typeof(CanvasRenderer));
            badge.layer = gameObject.layer;
            var rect = (RectTransform)badge.transform;
            rect.SetParent(transform.Find("Body"),false);
            rect.anchorMin = rect.anchorMax = new Vector2(.81f,.515f);
            rect.sizeDelta = new Vector2(66,66);
            rect.anchoredPosition = Vector2.zero;
            badge.AddComponent<TowerPlayBadge>().raycastTarget = false;
        }

        public void ConfigurePortraits(Sprite[] sprites) => portraits = sprites;

        public bool ApplyPortrait(int type, int grade = 1) =>
            TowerPresentation.ShowPortrait(transform.Find("Body/Icon").GetComponent<Image>(), portraits, type, grade);

        public static string IconSuffix(int type)
        {
            switch(type)
            {
                case 4: return "Tesla";
                case 5: return "Flame";
                case 6: return "Mortar";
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

            _shown = tower;
            ApplyPortrait(tower.Type,tower.Level);
            TowerGradeInlay.Apply(body.Find("Grade"), tower.Level);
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
