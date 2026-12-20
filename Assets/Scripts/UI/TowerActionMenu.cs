using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>Nonmodal tower actions owned by the HUD. Only More opens the details prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerActionMenu : MonoBehaviour
    {
        [SerializeField] private RectTransform menu;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Button sellButton;
        [SerializeField] private Button moreButton;
        // 保留预制体引用，射程由三维战场绘制。
        [SerializeField] private RectTransform backdrop;
        [SerializeField] private TMP_Text upgradeLabel;
        [SerializeField] private TMP_Text upgradePrice;
        [SerializeField] private TMP_Text sellLabel;
        [SerializeField] private TMP_Text sellPrice;
        [SerializeField] private TMP_Text moreLabel;

        public void Configure(RectTransform actions, Button upgrade, Button sell, Button more)
        {
            menu=actions; upgradeButton=upgrade; sellButton=sell; moreButton=more;
            upgradeLabel=upgrade.transform.Find("Label").GetComponent<TMP_Text>();
            upgradePrice=upgrade.transform.Find("PriceText").GetComponent<TMP_Text>();
            sellLabel=sell.transform.Find("Label").GetComponent<TMP_Text>();
            sellPrice=sell.transform.Find("PriceText").GetComponent<TMP_Text>();
            moreLabel=more.transform.Find("Label").GetComponent<TMP_Text>();
            // 背景圆盘（生成器已在 Configure 前建好节点）；prefab 里直接序列化引用，运行时免 Find
            backdrop=actions.Find("Backdrop") as RectTransform;
        }

        internal void Bind(UnityEngine.Events.UnityAction upgrade, UnityEngine.Events.UnityAction sell,
            UnityEngine.Events.UnityAction more)
        {
            menu.gameObject.SetActive(false);
            if (backdrop) backdrop.gameObject.SetActive(false);
            upgradeButton.onClick.AddListener(upgrade);
            sellButton.onClick.AddListener(sell);
            moreButton.onClick.AddListener(more);
        }

        internal Button UpgradeButton => upgradeButton;
        Vector2 _lastAnchor;
        Rect _lastBounds;
        Language _language;
        internal RectTransform Place(AOT.BattleHud hud, Vector2 local, Rect bounds)
        {
            bool opening = !menu.gameObject.activeSelf;
            if (opening || local != _lastAnchor || bounds != _lastBounds)
            {
                if (!TryGetButtonPositions(local, bounds, out var upgrade, out var sell, out var more)) return null;
                menu.localPosition = local;
                ((RectTransform)upgradeButton.transform).anchoredPosition = upgrade - local;
                ((RectTransform)sellButton.transform).anchoredPosition = sell - local;
                ((RectTransform)moreButton.transform).anchoredPosition = more - local;
                _lastAnchor = local;
                _lastBounds = bounds;
            }
            if (opening || _language != LanguageManager.Current)
            {
                _language = LanguageManager.Current;
                upgradeLabel.text = hud.mergeLabel ?? Localization.Get("Upgrade") ?? "升级";
                sellLabel.text = hud.recycleLabel ?? Localization.Get("Sell") ?? "出售";
                moreLabel.text = Localization.Get("More") ?? "更多";
            }
            upgradeButton.interactable = hud.canUpgrade;
            sellButton.interactable = hud.canSell;
            upgradePrice.text = hud.hasNext ? hud.upgradeCost ?? "—" : Localization.Get("MAX") ?? "满级";
            upgradePrice.color = hud.hasNext && !hud.canUpgrade ? new Color(1, .61f, .41f) : new Color(1, .87f, .49f);
            sellPrice.text = hud.canSell ? hud.refund : "—";
            return menu;
        }

        public static bool TryGetButtonPositions(Vector2 target, Rect bounds,
            out Vector2 upgrade, out Vector2 sell, out Vector2 more)
        {
            // Include the visible button rim and the same gutters used by the board.
            Rect centers = Rect.MinMaxRect(bounds.xMin + TacticalForgeLayout.BattleSideInset + 66,
                bounds.yMin + TacticalForgeLayout.BattleVerticalInset + 66,
                bounds.xMax - TacticalForgeLayout.BattleSideInset - 66,
                bounds.yMax - TacticalForgeLayout.BattleVerticalInset - 66);
            upgrade = target + new Vector2(0, 146);
            sell = target + new Vector2(-126, -72);
            more = target + new Vector2(126, -72);
            if (Fits(centers, upgrade) && Fits(centers, sell) && Fits(centers, more)) return true;

            float inward = Mathf.Atan2(bounds.center.y - target.y, bounds.center.x - target.x) * Mathf.Rad2Deg;
            // A fan still lies on a circle around the real tower. Tighter corner fans
            // use a larger radius so the 124px buttons retain at least an 8px gap.
            for (int shape = 0; shape < 3; shape++)
            {
                float radius = shape == 0 ? 180 : shape == 1 ? 220 : 280;
                float spread = shape == 0 ? 120 : shape == 1 ? 80 : 60;
                for (int step = 0; step < 24; step++)
                {
                    float turn = step == 0 ? 0 : ((step + 1) / 2) * 15 * (step % 2 == 1 ? 1 : -1);
                    float angle = inward + turn;
                    upgrade = target + Direction(angle + spread * .5f) * radius;
                    sell = target + Direction(angle) * radius;
                    more = target + Direction(angle - spread * .5f) * radius;
                    if (Fits(centers, upgrade) && Fits(centers, sell) && Fits(centers, more)) return true;
                }
            }
            return false;
        }

        private static Vector2 Direction(float degrees)
        { float angle = degrees * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)); }
        private static bool Fits(Rect bounds, Vector2 point)
        { return point.x >= bounds.xMin && point.x <= bounds.xMax && point.y >= bounds.yMin && point.y <= bounds.yMax; }
    }
}
