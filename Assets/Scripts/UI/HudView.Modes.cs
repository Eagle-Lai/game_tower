using FTProject.AOT;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    public partial class HudView
    {
        BattleHud _mode;
        CanvasGroup _input;
        TowerBuildMenu _build;
        TowerActionMenu _actions;
        TMP_Text _primary, _routeText;
        RectTransform _routeBar;
        int _currentSteps = -1, _previewSteps = -1;
        bool _routeChanged;
        string _issue;
        Canvas _canvas;
        Button _dismissMask;
        RectTransform _visibleMenu;
        int _lastActionFrame = -1;
        int _wave = -1, _waves;
        float _lastSpeed = -1;
        bool _lastPause, _runningArt;
        Language _language;
        bool ModeInput => _mode != null && _input.interactable && _mode.interactive &&
                          !ModePort.Busy && BattlePointer.CanActivate && !SharedBattleControls.HasModal;

        bool TryBeginAction()
        {
            if (!ModeInput || _lastActionFrame == Time.frameCount) return false;
            _lastActionFrame = Time.frameCount;
            return true;
        }

        void WarnUnavailable(int slot)
        {
            if (_mode.Shortfall(slot) > 0) { WarnCost(_mode.Shortfall(slot)); return; }
            if (_mode.showsStock || _mode.prices[slot] != "—" || !TryBeginAction()) return;
            GameAudio.Play(SoundCue.UiInvalid);
            _mode.feedback?.Invoke(_language == Language.English ? "This tower is unavailable in this battle" :
                _language == Language.ChineseTraditional ? "本局未攜帶此塔" : "本局未携带此塔");
        }

        void WarnCost(int missing)
        {
            if (missing <= 0 || !TryBeginAction()) return;
            BattlePointer.SuppressRelease();
            GameAudio.Play(SoundCue.TowerBuildFail);
            _mode.feedback?.Invoke(SharedBattleControls.MissingGold(missing));
        }

        void Dispatch(System.Action command)
        {
            if (command != null && TryBeginAction()) command();
        }

        internal void BindMode(BattleHud mode)
        {
            _mode = mode;
            _input = GetComponent<CanvasGroup>();
            _canvas = GetComponentInParent<Canvas>();
            _build = GetComponent<TowerBuildMenu>();
            _actions = GetComponent<TowerActionMenu>();
            _build.Bind(slot =>
            {
                if (mode.showBuild && mode.available[slot] && TryBeginAction()) mode.build(slot);
            }, WarnUnavailable);
            var upgrade = _actions.UpgradeButton;
            var cost = upgrade.GetComponent<TowerDragButton>() ?? upgrade.gameObject.AddComponent<TowerDragButton>();
            cost.OnPressed = () => { if (!mode.canUpgrade) WarnCost(mode.upgradeShortfall); };
            _actions.Bind(() => Dispatch(mode.upgrade), () => Dispatch(mode.sell), () => Dispatch(mode.more));
            if (mode.primary != null) _primary = CreatePrimaryButton();
        }

        // 只有五路守城需要底栏的召唤、回收和调位确认按钮。
        TMP_Text CreatePrimaryButton()
        {
            // The speed button already has the right sliced background, font,
            // outline and background-only highlight. Runtime listeners are not cloned.
            var button = Instantiate(_speedButton, transform, false);
            button.name = "GuardAction";
            button.onClick.AddListener(() => Dispatch(_mode.primary));
            var root = (RectTransform)button.transform;
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.sizeDelta = new Vector2(278, 80);
            var label = button.transform.Find("Label").GetComponent<TMP_Text>();
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12, 8);
            rect.offsetMax = new Vector2(-12, -8);
            label.enableAutoSizing = true;
            label.fontSizeMin = 15;
            label.fontSizeMax = 28;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            button.targetGraphic = button.GetComponent<Image>();
            LanguageManager.ApplyFont(label);
            return label;
        }

        Camera UiCamera => _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;

        internal bool OverPrimary(Vector2 pixel) => _primary &&
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_primary.transform.parent, pixel, UiCamera);

        internal void RefreshMode()
        {
            var m = _mode;
            _input.blocksRaycasts = _input.interactable =
                m.interactive && !ModePort.Busy && !SharedBattleControls.HasModal;
            if (!_input.interactable) CancelTowerPress();
            _goldText.SetText("{0}", m.gold);
            _hpText.SetText("{0}/{1}", m.hp, m.maxHp);
            bool translated = _language != LanguageManager.Current;
            _language = LanguageManager.Current;
            if (_wave != m.wave || _waves != m.waves || translated)
            {
                _wave = m.wave;
                _waves = m.waves;
                _roundText.text = Localization.Get("Wave {0} of {1}", _wave, _waves) ?? $"{_wave} / {_waves}";
            }
            if (_lastSpeed != m.speed || _lastPause != m.paused || translated)
            {
                _speedLabel.text = "×" + m.speed.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
                _pauseButton.transform.Find("Symbol")?.gameObject.SetActive(!m.paused);
                _pauseButton.transform.Find("Resume")?.gameObject.SetActive(m.paused);
                _pauseLabel.text = m.paused ? Localization.Get("Continue") ?? "继续" : Localization.Get("Pause") ?? "暂停";
                _lastSpeed = m.speed;
                _lastPause = m.paused;
            }
            SetText(_startLabel, m.startLabel);
            if (_runningArt != (m.running || m.finished)) SetRunningArt(_runningArt = m.running || m.finished);
            // 暂停期间保留布阵和波次回退，开波与切档需先主动继续。
            _startButton.interactable = m.canStart && !m.paused;
            _speedButton.interactable = !m.paused && !m.finished;
            _restartWaveButton.interactable = m.canRestart;
            _previousWaveButton.interactable = m.canPrevious;
            for (int i = 0; i < _towerButtons.Length; i++)
            {
                var button = _towerButtons[i];
                if (!button.gameObject.activeSelf) button.gameObject.SetActive(true);
                button.interactable = m.available[i];
                SetText(_towerPriceTexts[i], m.prices[i]);
            }
            float k = Mathf.Min(1, Mathf.Min(_hudRect.rect.width / 1920, _hudRect.rect.height / 1080));
            if (_primary)
            {
                var rt = (RectTransform)_primary.transform.parent;
                rt.localScale = new Vector3(k, k, 1);
                rt.anchoredPosition = new Vector2(1214, 76) * k;
                SetText(_primary, m.primaryLabel);
            }
            RefreshRouteBar(m, k, translated);
            RefreshContext();
            int selected = m.hoverSlot >= 0 ? m.hoverSlot : m.activeSlot;
            for (int i = 0; i < _activeFrames.Length; i++)
                _activeFrames[i].enabled = _input.interactable && i == selected;
        }

        // The strip between the last tower and Start stays clear of the board and of notices.
        void RefreshRouteBar(BattleHud mode, float scale, bool translated)
        {
            bool show = _input.interactable && (mode.previewSteps > 0 || !string.IsNullOrEmpty(mode.placementIssue));
            if (!show)
            {
                if (_routeBar) _routeBar.gameObject.SetActive(false);
                _currentSteps = -1;
                return;
            }
            if (!_routeBar)
            {
                var bg = new GameObject("PlacementSummary", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                bg.color = new Color32(12, 29, 43, 245);
                bg.raycastTarget = false;
                _routeBar = bg.rectTransform;
                _routeBar.SetParent(transform, false);
                _routeBar.anchorMin = _routeBar.anchorMax = Vector2.zero;
                _routeBar.sizeDelta = new Vector2(476, 38);
                _routeText = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
                var rect = _routeText.rectTransform;
                rect.SetParent(_routeBar, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(8, 1);
                rect.offsetMax = -rect.offsetMin;
                _routeText.raycastTarget = false;
                _routeText.richText = true;
                _routeText.enableWordWrapping = false;
                _routeText.alignment = TextAlignmentOptions.Center;
                _routeText.enableAutoSizing = true;
                _routeText.fontSizeMin = 14;
                _routeText.fontSizeMax = 25;
                _routeText.font = _speedLabel.font;
            }
            _routeBar.anchoredPosition = new Vector2(1316, 144) * scale;
            _routeBar.localScale = new Vector3(scale, scale, 1);
            _routeBar.gameObject.SetActive(true);
            if (!translated && _currentSteps == mode.currentSteps && _previewSteps == mode.previewSteps &&
                _routeChanged == mode.routeChanged && _issue == mode.placementIssue) return;
            _routeChanged = mode.routeChanged;
            _currentSteps = mode.currentSteps;
            _previewSteps = mode.previewSteps;
            _issue = mode.placementIssue;
            LanguageManager.ApplyFont(_routeText);
            bool english = _language == Language.English;
            bool traditional = _language == Language.ChineseTraditional;
            _routeText.color = Color.white;
            if (!string.IsNullOrEmpty(_issue))
            {
                _routeText.text = $"<color=#FFA68A>{_issue}</color>";
                return;
            }
            string unit = english ? "" : " 步";
            string current = english ? "Current" : traditional ? "當前" : "当前";
            string unchanged = english ? "Route unchanged" : traditional ? "原路不變" : "原路不变";
            string after = english ? "Would reroute" : traditional ? "建後改道" : "建后改道";
            string legend = _routeChanged
                ? $"<color=#35E0FF>{current}  {_currentSteps}{unit}</color>    <color=#FFC94D>{after}  {_previewSteps}{unit}</color>"
                : $"<color=#35E0FF>{unchanged}  {_currentSteps}{unit}</color>";
            _routeText.text = $"{legend}    Δ {_previewSteps - _currentSteps:+0;-0;0}";
        }

        void RefreshContext()
        {
            RectTransform menu = null;
            if (_input.interactable && (_mode.showBuild || _mode.showActions))
            {
                var camera = Camera.main;
                var point = camera ? camera.WorldToScreenPoint(_mode.anchor) : Vector3.zero;
                if (point.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        _hudRect, point, UiCamera, out Vector2 local))
                    menu = _mode.showBuild ? _build.Place(_mode, local, _hudRect.rect)
                                           : _actions.Place(_mode, local, _hudRect.rect);
            }
            int hovered = menu && _mode.showBuild && ModeInput && !_mode.showsStock
                ? _build.HoveredSlot(BattlePointer.Position, UiCamera) : -1;
            if (hovered != _mode.hoverSlot)
            {
                _mode.hoverSlot = hovered;
                _mode.previewBuild?.Invoke(hovered);
            }
            if (_visibleMenu == menu) return;
            if (_visibleMenu) _visibleMenu.gameObject.SetActive(false);
            _visibleMenu = menu;
            if (_dismissMask) _dismissMask.gameObject.SetActive(false);
            if (!menu) return;
            if (_mode.dismiss != null)
            {
                if (!_dismissMask) CreateMask(menu.parent);
                _dismissMask.transform.SetAsLastSibling();
                _dismissMask.gameObject.SetActive(true);
            }
            menu.SetAsLastSibling();
            menu.gameObject.SetActive(true);
            // The mask consumes board taps, while the HUD keeps its own commands.
            _pauseButton.transform.SetAsLastSibling();
            _restartWaveButton.transform.SetAsLastSibling();
            _previousWaveButton.transform.SetAsLastSibling();
            transform.Find("Btn_Intro").SetAsLastSibling();
            _startButton.transform.SetAsLastSibling();
            _speedButton.transform.SetAsLastSibling();
            if (_primary) _primary.transform.parent.SetAsLastSibling();
        }

        void CreateMask(Transform parent)
        {
            var mask = new GameObject("TowerDismissMask", typeof(RectTransform), typeof(Image));
            mask.SetActive(false);
            var rect = (RectTransform)mask.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            mask.AddComponent<UIFullScreenBackground>();
            var image = mask.GetComponent<Image>();
            image.color = Color.clear;
            _dismissMask = mask.AddComponent<Button>();
            _dismissMask.targetGraphic = image;
            _dismissMask.transition = Selectable.Transition.None;
            _dismissMask.navigation = new Navigation { mode = Navigation.Mode.None };
            _dismissMask.onClick.AddListener(() => Dispatch(_mode.dismiss));
        }
    }
}
