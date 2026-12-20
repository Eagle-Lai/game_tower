using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>在选中格旁显示六个建造按钮，点击按钮之外的区域收起菜单。</summary>
    [DisallowMultipleComponent]
    public sealed class TowerBuildMenu : MonoBehaviour
    {
        [SerializeField] private RectTransform menu;
        [SerializeField] private Button normalButton;    // type=1 单体（BuildBtn_Normal）
        [SerializeField] private Button powerButton;     // type=2 火力（BuildBtn_Power）
        [SerializeField] private Button retardButton;    // type=3 减速（BuildBtn_Retard；节点名 Retard ↔ 枚举 Slow，映射口径见 HudView）

        /// <summary>价格文字颜色：可负担 = 金色，买不起 = 红。</summary>
        private static readonly Color PriceColor = new Color(1f, 0.94f, 0.74f, 1f);
        private static readonly Color PriceBlockedColor = new Color(1f, 0.60f, 0.42f, 1f);
        private static readonly Color ButtonFaceColor = Color.clear;
        private static readonly Color PriceBadgeColor = new Color(0.29f, 0.205f, 0.075f, 1f);
        private static readonly Color CoinColor = new Color(1f, 0.76f, 0.24f, 1f);
        private static readonly Color BackdropColor = new Color(0.12f, 0.22f, 0.31f, 0.28f);
        private static readonly Color[] ButtonAccents =
        {
            new Color(1f, 0.43f, 0.32f, 1f),
            new Color(1f, 0.77f, 0.28f, 1f),
            new Color(0.34f, 0.82f, 1f, 1f)
        };

        private readonly Button[] _buttons = new Button[TowerPresentation.KindCount];
        private readonly TMP_Text[] _nameLabels = new TMP_Text[TowerPresentation.KindCount];
        private readonly TMP_Text[] _priceTexts = new TMP_Text[TowerPresentation.KindCount];
        /// <summary>装饰圆盘（TowerBuildMenu/Backdrop），prefab 序列化引用；旧 prefab 缺失时 Awake 兜底 Find。</summary>
        [SerializeField] private RectTransform _backdrop;

        public void Configure(RectTransform actions, Button normal, Button power, Button retard)
        {
            menu = actions;
            _buttons[0] = normalButton = normal;
            _buttons[1] = powerButton = power;
            _buttons[2] = retardButton = retard;
            CacheButtons();
            _backdrop = actions != null ? actions.Find("Backdrop") as RectTransform : null;
            // The editor generator also calls Configure before saving the prefab.
            // Creating these children here keeps rebuilt prefabs and old prefabs visually aligned.
            ApplyButtonVisuals();
        }

        private void CacheButtons()
        {
            _buttons[0] = normalButton;
            _buttons[1] = powerButton;
            _buttons[2] = retardButton;
            for (int i = 3; i < _buttons.Length; i++)
                _buttons[i] = menu.Find("BuildBtn_" + TowerCodexItem.IconSuffix(i+1))?.GetComponent<Button>();
            for (int i = 0; i < _buttons.Length; i++)
            {
                if (_buttons[i] == null)
                {
                    continue;
                }
                Transform label = _buttons[i].transform.Find("Label");
                Transform price = _buttons[i].transform.Find("PriceText");
                _nameLabels[i] = label != null ? label.GetComponent<TMP_Text>() : null;
                _priceTexts[i] = price != null ? price.GetComponent<TMP_Text>() : null;
            }
        }

        private void ApplyButtonVisuals()
        {
            // The Songfeng prefab already carries the correct sliced sprites, padding and hit targets.
            var layout = GetComponent<TacticalForgeLayout>();
            if (layout && layout.UseSongfeng) return;
            if (_backdrop != null)
            {
                _backdrop.sizeDelta = new Vector2(340f, 340f);
                Image backdropImage = _backdrop.GetComponent<Image>();
                if (backdropImage != null)
                {
                    backdropImage.color = BackdropColor;
                    backdropImage.raycastTarget = false;
                }
            }

            for (int i = 0; i < _buttons.Length; i++)
            {
                Button button = _buttons[i];
                if (button == null)
                {
                    continue;
                }

                Image face = button.GetComponent<Image>();
                if (face == null)
                {
                    continue;
                }

                Color accent = ButtonAccents[i % ButtonAccents.Length];
                face.color = ButtonFaceColor;
                ColorBlock buttonColors = button.colors;
                buttonColors.normalColor = ButtonFaceColor;
                buttonColors.highlightedColor = new Color(accent.r, accent.g, accent.b, 0.1f);
                buttonColors.pressedColor = new Color(accent.r, accent.g, accent.b, 0.22f);
                buttonColors.selectedColor = new Color(accent.r, accent.g, accent.b, 0.14f);
                buttonColors.disabledColor = Color.clear;
                button.colors = buttonColors;
                Outline rim = button.GetComponent<Outline>();
                if (rim != null)
                {
                    rim.enabled = false;
                }

                Image well = EnsureChildImage(button.transform, "IconWell", face.sprite);
                SetChildRect(well.rectTransform, new Vector2(0f, 22f), new Vector2(84f, 84f));
                well.color = Color.clear;
                well.raycastTarget = false;
                well.transform.SetAsFirstSibling();

                // A sprite-less UI Image renders a straight-edged rectangular price plate.
                Image priceBadge = EnsureChildImage(button.transform, "PriceBadge", null);
                SetChildRect(priceBadge.rectTransform, new Vector2(0f, -48f), new Vector2(76f, 20f));
                priceBadge.color = PriceBadgeColor;
                priceBadge.raycastTarget = false;
                priceBadge.transform.SetSiblingIndex(1);
                Outline badgeRim = priceBadge.GetComponent<Outline>();
                if (badgeRim == null)
                {
                    badgeRim = priceBadge.gameObject.AddComponent<Outline>();
                }
                badgeRim.effectColor = new Color(accent.r, accent.g, accent.b, 0.82f);
                badgeRim.effectDistance = new Vector2(1f, -1f);

                Image coin = EnsureChildImage(button.transform, "PriceMark", face.sprite);
                SetChildRect(coin.rectTransform, new Vector2(-20f, -48f), new Vector2(10f, 10f));
                coin.color = CoinColor;
                coin.raycastTarget = false;
                coin.transform.SetSiblingIndex(2);

                Transform iconTransform = button.transform.Find("Icon");
                Image icon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
                if (icon != null)
                {
                    SetChildRect(icon.rectTransform, new Vector2(0f, 22f), new Vector2(68f, 68f));
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    Shadow shadow = icon.GetComponent<Shadow>();
                    if (shadow == null)
                    {
                        shadow = icon.gameObject.AddComponent<Shadow>();
                    }
                    shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
                    shadow.effectDistance = new Vector2(0f, -1f);
                }

                TMP_Text label = _nameLabels[i];
                if (label != null)
                {
                    SetChildRect(label.rectTransform, new Vector2(0f, -25f), new Vector2(108f, 22f));
                    label.fontSize = 19f;
                    label.fontSizeMin = 14f;
                    label.fontSizeMax = 19f;
                    label.fontWeight = FontWeight.SemiBold;
                    label.enableAutoSizing = true;
                    label.enableWordWrapping = false;
                    label.overflowMode = TextOverflowModes.Ellipsis;
                    label.alignment = TextAlignmentOptions.Center;
                    label.color = new Color(0.93f, 0.96f, 1f, 1f);
                    label.margin = Vector4.zero;
                }

                TMP_Text price = _priceTexts[i];
                if (price != null)
                {
                    SetChildRect(price.rectTransform, new Vector2(7f, -48f), new Vector2(40f, 20f));
                    price.fontSize = 18f;
                    price.fontSizeMin = 13f;
                    price.fontSizeMax = 18f;
                    price.fontWeight = FontWeight.Bold;
                    price.enableAutoSizing = true;
                    price.enableWordWrapping = false;
                    price.overflowMode = TextOverflowModes.Ellipsis;
                    price.alignment = TextAlignmentOptions.Center;
                    price.margin = Vector4.zero;
                }
            }
        }

        private static Image EnsureChildImage(Transform parent, string childName, Sprite sprite)
        {
            Transform child = parent.Find(childName);
            if (child == null)
            {
                GameObject imageObject = new GameObject(childName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                child = imageObject.transform;
                child.SetParent(parent, false);
            }

            Image image = child.GetComponent<Image>();
            if (image == null)
            {
                image = child.gameObject.AddComponent<Image>();
            }
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            return image;
        }

        private static void SetChildRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        internal void Bind(System.Action<int> build, System.Action<int> unavailable)
        {
            CacheButtons();
            ApplyButtonVisuals();
            menu.gameObject.SetActive(false);
            for (int i = 0; i < _buttons.Length; ++i)
            {
                int slot = i;
                var button = _buttons[i];
                if (!button) continue;
                button.onClick.AddListener(() => build(slot));
                var input = button.GetComponent<TowerDragButton>() ?? button.gameObject.AddComponent<TowerDragButton>();
                input.OnPressed = () => { if (!button.interactable) unavailable(slot); };
                ((RectTransform)button.transform).anchoredPosition = SlotPosition(slot);
            }
        }

        internal int HoveredSlot(Vector2 pixel, Camera camera)
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                var button = _buttons[i];
                if (button && button.isActiveAndEnabled && button.interactable &&
                    RectTransformUtility.RectangleContainsScreenPoint((RectTransform)button.transform, pixel, camera))
                    return i;
            }
            return -1;
        }

        public static Vector2 SlotPosition(int index) =>
            new Vector2((index % 3 - 1) * 166, index < 3 ? 91 : -91);

        Language _language;
        internal RectTransform Place(AOT.BattleHud hud, Vector2 local, Rect bounds)
        {
            float scale = Mathf.Min(1, Mathf.Min(bounds.width / 1120, bounds.height / 640));
            float offset = local.x < bounds.center.x ? 310 * scale : -310 * scale;
            menu.localScale = Vector3.one * scale;
            menu.localPosition = new Vector3(
                Mathf.Clamp(local.x + offset, bounds.xMin + 250 * scale, bounds.xMax - 250 * scale),
                Mathf.Clamp(local.y, bounds.yMin + 300 * scale, bounds.yMax - 300 * scale), 0);
            bool translate = !menu.gameObject.activeSelf || _language != LanguageManager.Current;
            _language = LanguageManager.Current;
            for (int i = 0; i < _buttons.Length; i++)
            {
                var button = _buttons[i];
                if (!button) continue;
                if (translate)
                {
                    var cfg = Configs.GetTowerByTypeAndLevelSilent(i + 1, 1);
                    if (cfg != null && _nameLabels[i]) _nameLabels[i].text = TowerPresentation.BuildLabel(cfg.DisplayName);
                    button.gameObject.SetActive(true);
                }
                button.interactable = hud.available[i];
                if (!_priceTexts[i]) continue;
                _priceTexts[i].text = hud.prices[i];
                _priceTexts[i].color = button.interactable ? PriceColor : PriceBlockedColor;
            }
            return menu;
        }
    }
}
