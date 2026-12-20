using FTProject.AOT;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    public class TowerInfoView : BattlePanel
    {
        public const string LogicalName = "TowerInfoView";
        [SerializeField] Sprite[] portraits;
        public void ConfigurePortraits(Sprite[] values) => portraits = values;
        public bool PlaceOnLeft { get; private set; }

        Button upgrade, sell, range;
        TMP_Text upgradeLabel, sellLabel, hint;

        void Awake()
        {
            upgrade = Bind("Panel/UpgradeBtn", h => h.upgrade?.Invoke());
            sell = Bind("Panel/SellBtn", h => h.sell?.Invoke());
            range = Bind("Panel/RangeBtn", h => h.toggleRange?.Invoke());
            Bind("Panel/CloseBtn", h => h.back?.Invoke());
            Bind("Bg", h => h.back?.Invoke());
            upgradeLabel = Label("Panel/UpgradeBtn/Label");
            sellLabel = Label("Panel/SellBtn/Label");
            hint = Label("Panel/UpgradeInfo");
        }

        protected override void Render(BattleHud hud)
        {
            transform.Find("Bg").gameObject.SetActive(true);
            transform.Find("Panel").gameObject.SetActive(true);
            var camera = Camera.main;
            PlaceOnLeft = camera && camera.WorldToScreenPoint(hud.anchor).x > Screen.width * .5f;
            GetComponent<TacticalForgeLayout>()?.Refresh();
            hud.describe?.Invoke();
            RenderComparison(hud);
            upgrade.interactable = hud.canUpgrade;
            sell.interactable = hud.canSell;
            upgradeLabel.text = hud.upgradeLabel ?? (hud.hasNext
                ? Localization.Get("Upgrade") + " " + hud.upgradeCost : Localization.Get("MAX"));
            sellLabel.text = hud.sellLabel ?? Localization.Get("Sell") + " " + hud.refund;
            hint.text = hud.upgradeShortfall > 0
                ? SharedBattleControls.MissingGold(hud.upgradeShortfall) + "  ·  " + hud.towerHint
                : hud.towerHint;
            range.transform.Find("Check/Tick")?.gameObject.SetActive(hud.rangeVisible);
            range.GetComponentInChildren<TMP_Text>().text = Localization.Get("Range") ?? "Range";
        }

        void RenderComparison(BattleHud mode)
        {
            var panel = transform.Find("Panel");
            var icon = panel.Find("TowerIcon").GetComponent<Image>();
            var upgraded = panel.Find("NextIcon").GetComponent<Image>();
            bool hasNext = mode.hasNext;
            Label("Panel/Title").text = mode.towerName;
            TowerPresentation.ShowPortrait(icon, portraits, mode.towerType, mode.level);
            icon.rectTransform.anchoredPosition = new Vector2(hasNext ? 199 : 355, -161.5f);
            upgraded.gameObject.SetActive(hasNext);
            panel.Find("Arrow").gameObject.SetActive(hasNext);
            if (hasNext) TowerPresentation.ShowPortrait(upgraded, portraits, mode.towerType, mode.level + 1);
            for (int i = 0; i < mode.attributes.Length; i++)
            {
                var row = panel.Find("Row" + i);
                row.gameObject.SetActive(!string.IsNullOrEmpty(mode.attributes[i]));
                row.Find("Label").GetComponent<TMP_Text>().text = mode.attributes[i];
                var value = row.Find("Current").GetComponent<TMP_Text>();
                value.text = mode.current[i];
                value.rectTransform.anchoredPosition = new Vector2(hasNext ? 283 : 463, -23.5f);
                row.Find("Arrow").gameObject.SetActive(hasNext);
                var next = row.Find("Next").GetComponent<TMP_Text>();
                next.text = hasNext ? mode.next[i] : "";
                if (i == 0)
                {
                    value.color = TowerGradePalette.For(mode.level).Text;
                    if (hasNext) next.color = TowerGradePalette.For(mode.level + 1).Text;
                }
            }
        }

#if UNITY_EDITOR
        public void Show(BaseTower tower)
        {
            var hud = new BattleHud { anchor = BattleProjection.Anchor(tower.Position) };
            CampaignBattleHud.ReadTower(hud, tower);
            CampaignBattleHud.Describe(hud, tower.Config, Localization.Get);
            BindMode(hud);
        }

        public void ShowComparison(TowerConfig current, TowerConfig next, System.Func<string, string> translate)
        {
            var hud = new BattleHud();
            CampaignBattleHud.Describe(hud, current, next, translate);
            RenderComparison(hud);
        }
#endif
    }
}
