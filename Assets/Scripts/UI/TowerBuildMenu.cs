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

        /// <summary>建造按钮对应的塔型（下标与 _buttons 对齐）。</summary>
        private static readonly int[] ButtonTypes = { 1, 2, 3, 4, 5, 6 };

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

        private readonly Button[] _buttons = new Button[ButtonTypes.Length];
        private readonly TMP_Text[] _nameLabels = new TMP_Text[ButtonTypes.Length];
        private readonly TMP_Text[] _priceTexts = new TMP_Text[ButtonTypes.Length];
        /// <summary>装饰圆盘（TowerBuildMenu/Backdrop），prefab 序列化引用；旧 prefab 缺失时 Awake 兜底 Find。</summary>
        [SerializeField] private RectTransform _backdrop;

        /// <summary>菜单当前锚定的格子；row &lt; 0 = 已收起。</summary>
        private int _row = -1;
        private int _col = -1;
        private RectTransform _root;
        private Button _dismissMask;
        private Canvas _canvas;
        private Camera _worldCamera;
        private int _lastActionFrame = -1;
        private Vector2 _lastAnchor;
        private Rect _lastBounds;
        private bool _hasPlacement;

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

        private void Awake()
        {
            _root = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>();
            if (menu == null || normalButton == null || powerButton == null || retardButton == null)
            {
                Debug.LogError("[TowerBuildMenu] HUD 建造圆盘节点缺失；请运行「Tools/塔防/Tactical Forge/更新实际 UI（保留 GUID）」重建 HudView.prefab。");
                enabled = false;
                return;
            }
            CacheButtons();
            // 旧 prefab 没序列化 backdrop 时兜底补一次 Find（新生成的 prefab 已带引用）
            if (_backdrop == null)
            {
                _backdrop = menu.Find("Backdrop") as RectTransform;
            }
            ApplyButtonVisuals();
            normalButton.onClick.AddListener(BuildNormal);
            powerButton.onClick.AddListener(BuildPower);
            retardButton.onClick.AddListener(BuildRetard);
            for (int i = 3; i < _buttons.Length; i++)
            {
                int slot = i;
                if (_buttons[i]) _buttons[i].onClick.AddListener(() => Build(slot));
            }
            SetVisible(false);
        }

        private void OnEnable()
        {
            EventDispatcher.AddEventListener<int, int>(EventName.BuildCellChosenEvent, ShowAt);
            EventDispatcher.AddEventListener<BaseTower>(EventName.TowerSelectedEvent, OnTowerSelected);
            EventDispatcher.AddEventListener(EventName.TowerDeselectedEvent, Hide);
            EventDispatcher.AddEventListener(EventName.BuildCellDismissedEvent, Hide);
            EventDispatcher.AddEventListener<int, int>(EventName.GoldChangeEvent, OnGoldChanged);
            EventDispatcher.AddEventListener<int>(EventName.LanguageChangedEvent, OnLanguageChanged);
        }

        private void OnDisable()
        {
            EventDispatcher.RemoveEventListener<int, int>(EventName.BuildCellChosenEvent, ShowAt);
            EventDispatcher.RemoveEventListener<BaseTower>(EventName.TowerSelectedEvent, OnTowerSelected);
            EventDispatcher.RemoveEventListener(EventName.TowerDeselectedEvent, Hide);
            EventDispatcher.RemoveEventListener(EventName.BuildCellDismissedEvent, Hide);
            EventDispatcher.RemoveEventListener<int, int>(EventName.GoldChangeEvent, OnGoldChanged);
            EventDispatcher.RemoveEventListener<int>(EventName.LanguageChangedEvent, OnLanguageChanged);
            Hide();
        }

        private void OnDestroy()
        {
            if (normalButton != null) normalButton.onClick.RemoveListener(BuildNormal);
            if (powerButton != null) powerButton.onClick.RemoveListener(BuildPower);
            if (retardButton != null) retardButton.onClick.RemoveListener(BuildRetard);
            if (_dismissMask != null) _dismissMask.onClick.RemoveListener(Hide);
        }

        // ------------------------------------------------------------------
        // 打开 / 关闭
        // ------------------------------------------------------------------

        /// <summary>
        /// 在指定格打开（或平移到）建造圆盘；同一格再点一次 = 收起（toggle）。
        /// 【发送方保证】TowerPlacement 只在"空且可建且不堵路"的格子上发事件，
        /// 这里不再重复可建判定 —— 格子状态在菜单开着期间可能变化，点击落地时仍会校验。
        /// </summary>
        private void ShowAt(int row, int col)
        {
            if (_row == row && _col == col && menu != null && menu.gameObject.activeSelf)
            {
                Hide();
                return;
            }
            _row = row;
            _col = col;
            _hasPlacement = false;
            RefreshButtons();
            GameAudio.Play(SoundCue.UiClick);
            SetVisible(true);
        }

        private void Hide()
        {
            bool hadCell = _row >= 0;
            _row = -1;
            _col = -1;
            if (hadCell && TowerPlacement.Instance) TowerPlacement.Instance.ClearGroundFocus();
            _hasPlacement = false;
            SetVisible(false);
        }

        /// <summary>选中了某座塔 → 塔动作菜单接管，建造圆盘让位。</summary>
        private void OnTowerSelected(BaseTower tower)
        {
            Hide();
        }

        private void OnGoldChanged(int gold, int delta)
        {
            RefreshButtons();
        }

        private void OnLanguageChanged(int language)
        {
            RefreshButtons();
        }

        // ------------------------------------------------------------------
        // 每帧：跟随格子 + 屏幕边缘内收
        // ------------------------------------------------------------------

        private void LateUpdate()
        {
            bool visible = _row >= 0 && !HasModal();
            if (!visible)
            {
                SetVisible(false);
                return;
            }
            BoardView board = BoardView.Instance;
            if (board == null)
            {
                SetVisible(false);
                return;
            }
            if (_worldCamera == null)
            {
                _worldCamera = CameraController.Instance != null
                    ? CameraController.Instance.GetComponent<Camera>()
                    : Camera.main;
            }
            if (_worldCamera == null || _root == null)
            {
                SetVisible(false);
                return;
            }
            Vector2 world = board.CellCenter(_row, _col);
            Vector3 point = _worldCamera.WorldToScreenPoint(BattleProjection.Anchor(world));
            if (point.z <= 0)
            {
                SetVisible(false);
                return;
            }
            Camera uiCamera = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _canvas.worldCamera
                : null;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, point, uiCamera, out local))
            {
                return;
            }
            // 优先放到空间较大的一侧，留出选中格和穿过它的路线。
            if (!_hasPlacement || local != _lastAnchor || _root.rect != _lastBounds)
            {
                var bounds = _root.rect;
                float scale = Mathf.Min(1, bounds.width/1120, bounds.height/640);
                float offset = local.x < bounds.center.x ? 310*scale : -310*scale;
                menu.localScale = Vector3.one * scale;
                menu.localPosition = new Vector3(
                    Mathf.Clamp(local.x + offset, bounds.xMin+250*scale, bounds.xMax-250*scale),
                    Mathf.Clamp(local.y, bounds.yMin+300*scale, bounds.yMax-300*scale), 0);
                for (int i=0; i<_buttons.Length; i++)
                    if (_buttons[i]) ((RectTransform)_buttons[i].transform).anchoredPosition =
                        SlotPosition(i);
                _lastAnchor = local;
                _lastBounds = _root.rect;
                _hasPlacement = true;
            }
            SetVisible(true);
        }

        // ------------------------------------------------------------------
        // 按钮
        // ------------------------------------------------------------------

        /// <summary>按当前金币与语言刷新三颗按钮（塔名 / 价格 / 可负担性）；表里没有的塔型直接隐藏。</summary>
        public static Vector2 SlotPosition(int index) =>
            new Vector2((index%3-1)*166, index<3 ? 91 : -91);

        private void RefreshButtons()
        {
            PlayerDataManager pd = PlayerDataManager.Instance;
            var available = Configs.GetBaseTowers();
            for (int i = 0; i < _buttons.Length; i++)
            {
                Button button = _buttons[i];
                if (button == null)
                {
                    continue;
                }
                TowerConfig cfg = available.Find(t => t.Type == ButtonTypes[i]);
                if (cfg == null)
                {
                    // 与 HUD 塔按钮同口径：表里没这个塔型就不留"点了没反应"的死按钮
                    if (button.gameObject.activeSelf)
                    {
                        button.gameObject.SetActive(false);
                    }
                    continue;
                }
                if (!button.gameObject.activeSelf)
                {
                    button.gameObject.SetActive(true);
                }
                bool affordable = pd != null && pd.Gold >= cfg.Prices;
                button.interactable = affordable;
                if (_nameLabels[i] != null)
                {
                    _nameLabels[i].text = TowerPresentation.BuildLabel(cfg.DisplayName);
                }
                if (_priceTexts[i] != null)
                {
                    _priceTexts[i].text = cfg.Prices.ToString();
                    _priceTexts[i].color = affordable ? PriceColor : PriceBlockedColor;
                }
            }
        }

        private void BuildNormal() { Build(0); }
        private void BuildPower() { Build(1); }
        private void BuildRetard() { Build(2); }

        /// <summary>
        /// 点塔图标 → 在锚定格建造该塔型。
        /// 【校验只此一处】可建/无塔/金币/堵路全部由 TowerManager.TryBuild 负责
        /// （失败自带 Tips 与失败音效）；这里只做"格子状态在菜单开着期间是否已变"的轻量复查
        /// —— 变了就收起，不给玩家一个必假的按钮。
        /// </summary>
        private void Build(int index)
        {
            if (_row < 0 || _lastActionFrame == Time.frameCount || HasModal())
            {
                return;
            }
            _lastActionFrame = Time.frameCount;
            BoardView board = BoardView.Instance;
            if (board == null)
            {
                Hide();
                return;
            }
            CellData cell = board.GetCell(_row, _col);
            if (cell == null || !cell.IsBuildable || cell.HasTower)
            {
                GameAudio.Play(SoundCue.TowerBuildFail);
                EventDispatcher.TriggerEvent<string>(EventName.ShowTipEvent, cell != null && cell.HasTower
                    ? Localization.Get("Tower already there") : Localization.Get("Not Buildable Here"));
                Hide();
                return;
            }
            BaseTower tower = TowerManager.Instance.TryBuild(ButtonTypes[index], 1, _row, _col);
            if (tower != null)
            {
                // 建成即收起（想连建就再点下一格）；失败时 TryBuild 已给具体原因，圆盘保留可换塔型再试
                Hide();
            }
        }

        // ------------------------------------------------------------------
        // 工具
        // ------------------------------------------------------------------

        /// <summary>模态弹窗打开时圆盘让位（与 TowerActionMenu 同一张清单，新增弹窗两处都要补）。</summary>
        private static bool HasModal()
        {
            var ui = UIManager.Instance;
            return ui.IsOpen(TowerInfoView.LogicalName) || ui.IsOpen(SellConfirmView.LogicalName)
                || ui.IsOpen(PauseView.LogicalName) || ui.IsOpen(SettingView.LogicalName)
                || ui.IsOpen(GameIntroView.LogicalName) || ui.IsOpen(LevelClearView.LogicalName)
                || ui.IsOpen("ConfirmView");
        }

        private void EnsureDismissMask()
        {
            if (_dismissMask) return;

            // 与菜单同级，避免跟随选中格移动或缩放。外扩到根画布，覆盖安全区外的边缘。
            var mask = new GameObject("TowerBuildDismissMask", typeof(RectTransform), typeof(Image));
            mask.SetActive(false);
            var rect = (RectTransform)mask.transform;
            rect.SetParent(menu.parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            mask.AddComponent<UIFullScreenBackground>();

            var image = mask.GetComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = true;
            _dismissMask = mask.AddComponent<Button>();
            _dismissMask.targetGraphic = image;
            _dismissMask.transition = Selectable.Transition.None;
            _dismissMask.navigation = new Navigation { mode = Navigation.Mode.None };
            _dismissMask.onClick.AddListener(Hide);
        }

        private void SetVisible(bool value)
        {
            if (!menu) return;
            if (!value)
            {
                if (_dismissMask && _dismissMask.gameObject.activeSelf) _dismissMask.gameObject.SetActive(false);
                if (menu.gameObject.activeSelf) menu.gameObject.SetActive(false);
                return;
            }

            EnsureDismissMask();
            int last = menu.parent.childCount - 1;
            if (menu.GetSiblingIndex() != last || _dismissMask.transform.GetSiblingIndex() != last - 1)
            {
                _dismissMask.transform.SetAsLastSibling();
                menu.SetAsLastSibling();
            }
            if (!_dismissMask.gameObject.activeSelf) _dismissMask.gameObject.SetActive(true);
            if (!menu.gameObject.activeSelf) menu.gameObject.SetActive(true);
        }
    }
}
