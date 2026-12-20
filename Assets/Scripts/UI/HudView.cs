using FTProject.AOT;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>三个战场共用的固定按钮和建塔手势。回调由当前玩法绑定。</summary>
    public partial class HudView : MonoBehaviour
    {
        public const string LogicalName = "HudView";
        RectTransform _hudRect;
        TMP_Text _goldText, _hpText, _roundText, _startLabel, _speedLabel, _pauseLabel;
        Button _startButton, _speedButton, _pauseButton, _restartWaveButton, _previousWaveButton;
        readonly Button[] _towerButtons = new Button[BattleHud.TowerCount];
        readonly TMP_Text[] _towerPriceTexts = new TMP_Text[BattleHud.TowerCount];

        readonly Image[] _activeFrames = new Image[BattleHud.TowerCount];
        int _towerPressIndex = -1;
        float _towerPressTime;
        Vector2 _towerPressPos;
        bool _dragStarted;

        void Awake()
        {
            _hudRect = (RectTransform)transform;
            TMP_Text Label(string path) => transform.Find(path).GetComponent<TMP_Text>();
            Button Bind(string path, UnityEngine.Events.UnityAction click)
            {
                var button = transform.Find(path).GetComponent<Button>();
                button.onClick.AddListener(click);
                return button;
            }
            _goldText = Label("Bg_Gold/GoldText");
            _hpText = Label("Bg_Hp/HpText");
            _roundText = Label("Bg_Round/RoundText");
            _startLabel = Label("StartButton/Label");
            _speedLabel = Label("SpeedButton/Label");
            _pauseLabel = Label("Btn_Pause/Label");
            _startButton = Bind("StartButton", () => Dispatch(_mode?.start));
            _speedButton = Bind("SpeedButton", () => Dispatch(_mode?.cycleSpeed));
            _pauseButton = Bind("Btn_Pause", () => Dispatch(_mode?.pause));
            Bind("Btn_Intro", () => Dispatch(_mode?.menu));
            _restartWaveButton = Bind("Btn_RestartWave", () => Dispatch(_mode?.restart));
            _previousWaveButton = Bind("Btn_PreviousWave", () => Dispatch(_mode?.previous));
            for (int i = 0; i < _towerButtons.Length; i++)
            {
                int slot = i;
                string path = "Btn_Tower_" + TowerCodexItem.IconSuffix(i + 1);
                var button = _towerButtons[i] = Bind(path, () =>
                {
                    if (_mode != null && _mode.available[slot] && TryBeginAction()) _mode.tower(slot, false);
                });
                _towerPriceTexts[i] = Label(path + "/PriceText");
                var drag = button.GetComponent<TowerDragButton>();
                if (!drag) drag = button.gameObject.AddComponent<TowerDragButton>();
                drag.OnPressed = () =>
                {
                    if (_mode != null && !_mode.available[slot]) WarnUnavailable(slot);
                    else BeginPress(slot);
                };
                var mark = new GameObject("Selection", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                mark.rectTransform.SetParent(button.transform, false);
                mark.rectTransform.anchorMin = new Vector2(.12f, .03f);
                mark.rectTransform.anchorMax = new Vector2(.88f, .08f);
                mark.rectTransform.offsetMin = mark.rectTransform.offsetMax = Vector2.zero;
                mark.color = BattleStage.Gold;
                mark.raycastTarget = mark.enabled = false;
                _activeFrames[i] = mark;
                drag.OnReleased = () => EndPress(slot);
            }
        }

        void BeginPress(int slot)
        {
            if (_towerPressIndex >= 0 || !ModeInput || !_mode.available[slot]) return;
            _towerPressIndex = slot;
            _towerPressPos = BattlePointer.Position;
            _towerPressTime = Time.unscaledTime;
            _dragStarted = false;
        }

        void EndPress(int slot)
        {
            if (_towerPressIndex != slot) return;
            CheckDrag();
            // Unity 在 PointerUp 之后还可能派发同一帧的 Click。
            if (_dragStarted) _lastActionFrame = Time.frameCount;
            CancelTowerPress();
        }

        internal void CancelTowerPress()
        {
            _towerPressIndex = -1;
            _dragStarted = false;
        }

        void Update()
        {
            // Sample even when a modal owns the pointer so a second finger invalidates the entire press.
            if (!BattlePointer.Valid || BattlePointer.BackPressed) { CancelTowerPress(); return; }
            if (Input.GetKeyDown(KeyCode.P)) Dispatch(_mode?.pause);
            if (_towerPressIndex < 0) return;
            if (!ModeInput || !BattlePointer.Contact.held && !BattlePointer.Contact.up) CancelTowerPress();
            else CheckDrag();
        }

        void CheckDrag()
        {
            if (_dragStarted || !ModeInput || !_mode.available[_towerPressIndex]) return;
            Vector2 move = (Vector2)BattlePointer.Position - _towerPressPos;
            if (Time.unscaledTime - _towerPressTime < .25f && move.sqrMagnitude < 30f * 30f) return;
            if (!TryBeginAction()) return;
            _dragStarted = true;
            _mode.tower(_towerPressIndex, true);
        }

        public void SetRunningArt(bool running)
        {
            var active = transform.Find("StartButton/Running");
            if (!active) return;
            active.gameObject.SetActive(running);
            transform.Find("StartButton/Symbol").gameObject.SetActive(!running);
            var label = (RectTransform)transform.Find("StartButton/Label");
            label.anchoredPosition = new Vector2(running ? 174 : 211, -56);
            label.sizeDelta = new Vector2(running ? 246 : 184,119);
        }

        static void SetText(TMP_Text label, string value)
        {
            if (label && label.text != value) label.text = value;
        }

#if UNITY_EDITOR
        public void PreviewGold(int gold)
        {
            _goldText.text = gold.ToString();
            for (int i = 0; i < _towerButtons.Length; ++i)
            {
                _towerButtons[i].interactable = true;
                _towerPriceTexts[i].text = Configs.GetTowerByTypeAndLevelSilent(i + 1, 1)?.Prices.ToString() ?? "—";
            }
        }
#endif
    }
}
