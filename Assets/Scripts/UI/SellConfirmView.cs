using FTProject.AOT;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    public class SellConfirmView : BattlePanel
    {
        public const string LogicalName = "SellConfirmView";
        [SerializeField] Sprite[] portraits;
        public void ConfigurePortraits(Sprite[] values) => portraits = values;

        TMP_Text towerName, warning, refund;
        Image icon;
        Button confirm, cancel;
        bool pending;

        void Awake()
        {
            towerName = Label("Panel/TowerName");
            warning = Label("Panel/WarnText");
            refund = Label("Panel/RefundValue");
            icon = transform.Find("Panel/TowerIcon").GetComponent<Image>();
            confirm = Bind("Panel/ConfirmBtn", h =>
            {
                if (!pending && h.canSell) StartCoroutine(CommitSale());
            });
            cancel = Bind("Panel/CancelBtn", Cancel);
            Bind("Bg", Cancel);
            Bind("Panel/CloseBtn", Cancel);
        }

        void Cancel(BattleHud hud)
        {
            if (!pending) hud.back?.Invoke();
        }

        protected override void Render(BattleHud hud)
        {
            towerName.text = hud.towerName + "  " + (Localization.Get("Lv. {0}", hud.level) ?? "Lv. " + hud.level);
            refund.text = hud.refund;
            warning.text = hud.saleHint;
            if (hud.recycleLabel != null)
            {
                var title = transform.Find("Panel/TopBar/SellTitle");
                if (title) title.GetComponent<TMP_Text>().text = hud.recycleLabel;
                Label("Panel/ConfirmBtn/Label").text = hud.recycleLabel;
            }
            confirm.interactable = !pending && hud.canSell;
            cancel.interactable = !pending;
            TowerPresentation.ShowPortrait(icon, portraits, hud.towerType, hud.level);
        }

        System.Collections.IEnumerator CommitSale()
        {
            pending = true;
            confirm.interactable = cancel.interactable = false;
            yield return null;
            if (Mode.showSale && Mode.canSell && !BattlePointer.BackPressed && BattlePointer.Valid) Mode.confirmSale?.Invoke();
            pending = false;
            confirm.interactable = Mode.canSell;
            cancel.interactable = true;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            pending = false;
        }

#if UNITY_EDITOR
        public void Preview(BaseTower tower)
        {
            var hud = new BattleHud();
            CampaignBattleHud.ReadTower(hud, tower);
            BindMode(hud);
        }
#endif
    }
}
