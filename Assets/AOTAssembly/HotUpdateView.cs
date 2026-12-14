using TMPro;
using FTProject.AOT;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    public class HotUpdateView : MonoBehaviour
    {
        public const string LogicalName = "HotUpdateView";

        public const float FillMaxWidth = 900f;

        private const float SmoothSec = 0.25f;
        private const float IndeterminateCyclesPerSec = 0.8f;

        private static readonly Color Cyan = new Color(1f,.86f,.45f);
        private static readonly Color TextPrimary = new Color(1f,.95f,.8f);
        private static readonly Color TextSecondary = new Color(1f,.94f,.78f);
        private static readonly Color TextTertiary = new Color(1f,.9f,.72f);
        private static readonly Color Danger = new Color(1f,.66f,.42f);

        private TMP_Text _title;
        private TMP_Text _slogan;
        private TMP_Text _phaseText;
        private TMP_Text _percentText;
        private TMP_Text _sizeText;
        private TMP_Text _speedText;
        private TMP_Text _detailText;
        private TMP_Text _failText;
        private Transform _failPlate;
        private RectTransform _fill;
        private RectTransform _glow;
        private Button _pauseBtn;
        private Button _resumeBtn;
        private Button _retryBtn;
        private GameObject _buttonGroup;

        private float _target;
        private float _shown;
        private float _velocity;
        private bool _indeterminate;
        private float _indeterminateT;

        private long _lastBytes = -1;
        private float _lastBytesTime;
        private float _speedBytesPerSec;
        private long _totalBytes;
        private long _currentBytes;
        private int _currentCount;
        private int _totalCount;
        private bool _englishFallback;
        private Rect _lastSafeArea;

        // Boot runs before the hot-update assembly is loaded. It must fit the safe
        // area on its own, including when Android reports new dimensions after launch.
        public void FitPanel()
        {
            var root = (RectTransform)transform;
            var panel = root.Find("Panel") as RectTransform;
            if (!panel || root.rect.width <= 0 || root.rect.height <= 0) return;
            var image = root.Find("Bg")?.GetComponent<Image>();
            if (image) CanvasArtwork.Fit(image.rectTransform, image.sprite, CanvasArtwork.LoadingAnchor);
            _lastSafeArea = Screen.safeArea;
            var canvas = root.GetComponentInParent<Canvas>();
            var area = root.rect;
            // The Boot scene parents this view directly to BootCanvas. In Main the layer
            // already accounts for insets, so they must never be applied twice.
            if (canvas && canvas.transform == root.parent && canvas.renderMode != RenderMode.WorldSpace &&
                Screen.width > 0 && Screen.height > 0 && _lastSafeArea.width > 0 && _lastSafeArea.height > 0)
            {
                var ratio = new Vector2(area.width / Screen.width, area.height / Screen.height);
                area = new Rect(area.min + Vector2.Scale(_lastSafeArea.min, ratio),
                    Vector2.Scale(_lastSafeArea.size, ratio));
            }
            float scale = Mathf.Min(area.width / 1920f, area.height / 1080f);
            panel.localScale = new Vector3(scale, scale, 1);
            panel.anchoredPosition = area.center - root.rect.center
                - new Vector2(0, (area.height - 1080f * scale) * .34f);
        }

        private void OnRectTransformDimensionsChange() => FitPanel();

        private void Awake()
        {
            FitPanel();
            _failPlate = transform.Find("Panel/FailPlate");
            _title = FindText("Panel/HotTitle");
            _slogan = FindText("Panel/Subtitle");
            _phaseText = FindText("Panel/PhaseText");
            _percentText = FindText("Panel/PercentText");
            _sizeText = FindText("Panel/SizeText");
            _speedText = FindText("Panel/SpeedText");
            _detailText = FindText("Panel/DetailText");
            _failText = FindText("Panel/FailText");
            _fill = FindRect("Panel/ProgressBar/Fill");
            _glow = FindRect("Panel/ProgressBar/Glow");
            _pauseBtn = FindButton("Panel/BtnGroup/PauseBtn");
            _resumeBtn = FindButton("Panel/BtnGroup/ResumeBtn");
            _retryBtn = FindButton("Panel/BtnGroup/RetryBtn");
            var buttonGroup = transform.Find("Panel/BtnGroup");
            _buttonGroup = buttonGroup != null ? buttonGroup.gameObject : null;
            uint[] missingGlyphs;
            _englishFallback = _phaseText == null || _phaseText.font == null
                || !_phaseText.font.HasCharacters(BootLocalization.Get("Preparing"), out missingGlyphs, true, true);

            if (_title != null) _title.color = TextPrimary;
            if (_slogan != null) _slogan.color = TextSecondary;
            if (_percentText != null) _percentText.color = Cyan;
            if (_sizeText != null) _sizeText.color = TextSecondary;
            if (_speedText != null) _speedText.color = TextSecondary;
            if (_detailText != null) _detailText.color = TextTertiary;
            if (_failText != null)
            {
                _failText.color = Danger;
                _failText.enableWordWrapping = true;
                _failText.overflowMode = TextOverflowModes.Ellipsis;
                _failText.enableAutoSizing = true;
                _failText.fontSizeMin = 18;
                _failText.fontSizeMax = 34;
            }

            if (_pauseBtn != null) _pauseBtn.onClick.AddListener(OnClickPause);
            if (_resumeBtn != null) _resumeBtn.onClick.AddListener(OnClickResume);
            if (_retryBtn != null) _retryBtn.onClick.AddListener(OnClickRetry);

            _indeterminate = true;
            ApplyProgress(0f);
            ShowFail(string.Empty);
            SetButtonState(HotButtonState.None);
        }

        private void OnEnable()
        {
            BootUpdateSession.Changed += RenderSession;
            RenderSession();
        }
        private void OnDisable() { BootUpdateSession.Changed -= RenderSession; }
        private void RenderSession()
        {
            _indeterminate = BootUpdateSession.Stage < 0;
            _target = BootUpdateSession.Overall;
            SetPhase(Localize(BootUpdateSession.Paused ? "Paused" : BootUpdateSession.Phase));
            if (_title != null) _title.text = Localize("Title");
            if (_slogan != null) _slogan.text = Localize("Slogan");
            _currentCount = BootUpdateSession.Files; _totalCount = BootUpdateSession.TotalFiles;
            _currentBytes = BootUpdateSession.Bytes; _totalBytes = BootUpdateSession.TotalBytes;
            UpdateSpeed(_currentBytes);
            RefreshTexts();
            bool failed = BootUpdateSession.Phase == "Failed" || BootUpdateSession.Phase == "Restart";
            ShowFail(failed ? BootUpdateSession.Detail : "");
            if (!failed && _detailText != null && !string.IsNullOrEmpty(BootUpdateSession.Detail))
                _detailText.text = BootUpdateSession.Detail;
            SetButtonState(BootUpdateSession.Retry != null ? HotButtonState.Retry
                : BootUpdateSession.Paused && BootUpdateSession.Resume != null ? HotButtonState.Resume
                : BootUpdateSession.Pause != null ? HotButtonState.Pause : HotButtonState.None);
            SetLabel(_pauseBtn, "Pause"); SetLabel(_resumeBtn, "Resume"); SetLabel(_retryBtn, "Retry");
        }
        private string Localize(string key) { return _englishFallback ? BootLocalization.EnglishText(key) : BootLocalization.Get(key); }
        private void SetLabel(Button button, string key)
        {
            if (button != null) { var label = button.GetComponentInChildren<TMP_Text>(true); if (label != null) label.text = Localize(key); }
        }
        private void OnClickPause() { BootUpdateSession.Pause?.Invoke(); RenderSession(); }
        private void OnClickResume() { BootUpdateSession.Resume?.Invoke(); RenderSession(); }
        private void OnClickRetry()
        {
            var retry = BootUpdateSession.Retry;
            BootUpdateSession.Controls();
            retry?.Invoke();
        }

        private enum HotButtonState
        {
            None,
            Pause,
            Resume,
            Retry
        }

        private void SetPhase(string phase)
        {
            if (_phaseText != null)
            {
                _phaseText.text = phase;
                _phaseText.color = TextPrimary;
            }
        }

        private void SetButtonState(HotButtonState state)
        {
            // The prefab starts with the whole group hidden. Enabling only a child
            // leaves Retry/Pause/Resume invisible and prevents recovery on a clean APK.
            if (_buttonGroup != null) _buttonGroup.SetActive(state != HotButtonState.None);
            SetActive(_pauseBtn, state == HotButtonState.Pause);
            SetActive(_resumeBtn, state == HotButtonState.Resume);
            SetActive(_retryBtn, state == HotButtonState.Retry);
        }

        private static void SetActive(Button b, bool active)
        {
            if (b != null && b.gameObject.activeSelf != active)
            {
                b.gameObject.SetActive(active);
            }
        }

        private void ShowFail(string reason)
        {
            if (_failText == null)
            {
                return;
            }
            bool show = !string.IsNullOrEmpty(reason);
            if (_failPlate) _failPlate.gameObject.SetActive(show);
            _failText.text = show ? reason : string.Empty;
            if (_failText.gameObject.activeSelf != show)
            {
                _failText.gameObject.SetActive(show);
            }
        }

        private void UpdateSpeed(long bytes)
        {
            float now = Time.realtimeSinceStartup;
            if (_lastBytes < 0)
            {
                _lastBytes = bytes;
                _lastBytesTime = now;
                return;
            }
            float dt = now - _lastBytesTime;
            if (dt < 0.2f)
            {
                return;   // 采样太密会让速率数字剧烈抖动，看不出真实速度
            }
            _speedBytesPerSec = Mathf.Max(0, (bytes - _lastBytes) / dt);
            _lastBytes = bytes;
            _lastBytesTime = now;
        }

        private void RefreshTexts()
        {
            if (_sizeText != null)
            {
                _sizeText.text = _totalBytes > 0
                    ? string.Format("{0:F1} MB / {1:F1} MB", _currentBytes / 1048576f, _totalBytes / 1048576f)
                    : string.Empty;
            }
            if (_speedText != null)
            {
                float mbs = _speedBytesPerSec / 1048576f;
                string eta = "--:--";
                if (_speedBytesPerSec > 1024f && _totalBytes > _currentBytes)
                {
                    int left = Mathf.Max(0, Mathf.RoundToInt((_totalBytes - _currentBytes) / _speedBytesPerSec));
                    eta = string.Format("{0:00}:{1:00}", left / 60, left % 60);
                }
                _speedText.text = _totalBytes > 0 ? string.Format("{0:F1} MB/s  {1} {2}", mbs, Localize("ETA"), eta) : string.Empty;
            }
            if (_detailText != null)
            {
                _detailText.text = _totalCount > 0 ? string.Format("{0}/{1}", _currentCount, _totalCount) : string.Empty;
            }
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea) FitPanel();
            float dt = Time.unscaledDeltaTime;

            if (_indeterminate)
            {
                _indeterminateT += dt * IndeterminateCyclesPerSec;
                ApplyProgress(_target);
                if (_percentText != null)
                {
                    _percentText.text = Localize("Overall") + " " + Mathf.RoundToInt(_target * 100f) + "%  | " + Localize("Stage") + " ...";
                }
                return;
            }

            _shown = Mathf.SmoothDamp(_shown, _target, ref _velocity, SmoothSec, Mathf.Infinity, dt);
            if (Mathf.Abs(_shown - _target) < 0.0005f)
            {
                _shown = _target;
                _velocity = 0f;
            }
            ApplyProgress(_shown);
        }

        private void ApplyProgress(float t)
        {
            float clamped = Mathf.Clamp01(t);
            HotUpdateView.SetFillWidth(_fill, clamped);
            HotUpdateView.SetFillWidth(_glow, clamped);
            if (_percentText != null && !_indeterminate)
            {
                _percentText.text = Localize("Overall") + " " + Mathf.RoundToInt(clamped * 100f) + "% | " + Localize("Stage") + " " + Mathf.RoundToInt(Mathf.Clamp01(BootUpdateSession.Stage) * 100f) + "%";
            }
        }

        public static void SetFillWidth(RectTransform rt, float t)
        {
            if (rt == null)
            {
                return;
            }
            Vector2 size = rt.sizeDelta;
            // Both loading screens use a left-pivot fill with symmetric insets.
            float width = rt.parent is RectTransform bar ? bar.rect.width : FillMaxWidth;
            size.x = Mathf.Max(0, width - 2f * rt.anchoredPosition.x) * Mathf.Clamp01(t);
            rt.sizeDelta = size;
        }

        private TMP_Text FindText(string path)
        {
            Transform tr = transform.Find(path);
            if (tr == null)
            {
                Debug.LogWarning("[HotUpdate] 缺少文本节点「" + path + "」");
                return null;
            }
            return tr.GetComponent<TMP_Text>();
        }

        private RectTransform FindRect(string path)
        {
            Transform tr = transform.Find(path);
            if (tr == null)
            {
                Debug.LogWarning("[HotUpdate] 缺少矩形节点「" + path + "」");
                return null;
            }
            return tr as RectTransform;
        }

        private Button FindButton(string path)
        {
            Transform tr = transform.Find(path);
            if (tr == null)
            {
                Debug.LogWarning("[HotUpdate] 缺少按钮节点「" + path + "」");
                return null;
            }
            return tr.GetComponent<Button>();
        }
    }
}
