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
        TMP_Text _primary, _secondary, _utility;
        Canvas _canvas;
        Button _dismissMask;
        RectTransform _visibleMenu;
        int _lastActionFrame = -1;
        int _wave = -1, _waves;
        float _lastSpeed = -1;
        bool _lastPause, _runningArt;
        Language _language;
        bool ModeInput => _mode != null && _input.interactable && _mode.interactive &&
                          !ModePort.Busy && BattlePointer.Valid && !SharedBattleControls.HasModal;

        bool TryBeginAction()
        {
            if (!ModeInput || _lastActionFrame == Time.frameCount) return false;
            _lastActionFrame = Time.frameCount;
            return true;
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
            });
            _actions.Bind(() => Dispatch(mode.upgrade), () => Dispatch(mode.sell), () => Dispatch(mode.more));
            _primary = Extra("ModePrimary", mode.primary);
            _secondary = Extra("ModeSecondary", mode.secondary);
            _utility = Extra("ModeUtility", mode.utility);
        }

        TMP_Text Extra(string key, System.Action action)
        {
            if (action == null) return null;
            // The speed button already has the right sliced background, font,
            // outline and background-only highlight. Runtime listeners are not cloned.
            var button = Instantiate(_speedButton, transform, false);
            button.name = key;
            button.onClick.AddListener(() => Dispatch(action));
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
            _startButton.interactable = m.canStart;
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
            void Place(TMP_Text label, string value, Vector2 anchor, float x, float y, float width)
            {
                if (!label) return;
                var rt = (RectTransform)label.transform.parent;
                rt.anchorMin = rt.anchorMax = anchor;
                rt.localScale = new Vector3(k, k, 1);
                rt.anchoredPosition = new Vector2(x, y) * k;
                rt.sizeDelta = new Vector2(width, 80);
                SetText(label, value);
            }
            // Empty spaces between the original HP / round and tower / speed controls.
            Place(_primary, m.primaryLabel, Vector2.zero, 1214, 76, 278);
            Place(_secondary, m.secondaryLabel, Vector2.up, 541, -56, 120);
            Place(_utility, m.utilityLabel, Vector2.up, 672, -56, 120);
            RefreshContext();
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
