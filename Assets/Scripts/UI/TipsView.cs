using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FTProject
{
    /// <summary>
    /// 浮动提示（P0-9）。
    /// 监听 ShowTipEvent，把消息排队显示，避免短时间内多条提示互相覆盖
    ///（塔防里"金币不足"很容易在一秒内被触发好几次）。
    ///
    /// 节点：根 TipsView（CanvasGroup + 本脚本）→ 子节点 TipBar（定位容器）→ 其下 TipText(TMP)
    /// （★ 2026-10-15 手工版把 TipText 从 root 直挂改为挂在 TipBar 之下，随条一起动）
    /// 松风别苑使用九宫格提示底板，战斗中只占用顶部工具栏和棋盘间的空隙。
    /// </summary>
    public class TipsView : MonoBehaviour
    {
        /// <summary>单条提示的显示时长（秒）</summary>
        private const float HoldSec = AOT.BattleHud.NoticeSeconds;
        /// <summary>淡入/淡出时长（秒）</summary>
        private const float FadeSec = 0.15f;

        private sealed class Tip
        {
            public string Message;
            public float Remain;
            public Color Color;
        }

        private readonly Queue<Tip> _queue = new Queue<Tip>(8);
        private TMP_Text _text;
        private CanvasGroup _group;
        private float _alpha;
        private float _fadeTarget;
        private bool _showing;
        private string _countdown;
        private RectTransform _bar;
        private Vector2 _defaultPosition, _defaultSize;
        private bool _battleLayout;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            if (_group == null)
            {
                _group = gameObject.AddComponent<CanvasGroup>();
            }
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _alpha = 0f;
            _group.alpha = 0f;

            Transform tr = transform.Find("TipBar/TipText");
            if (tr == null)
            {
                Debug.LogError("[Tips] 缺少子节点「TipBar/TipText」（prefab 与 TipsView.cs 不一致）");
            }
            else
            {
                _bar = tr.parent as RectTransform;
                _defaultPosition = _bar.anchoredPosition;
                _defaultSize = _bar.sizeDelta;
                _text = tr.GetComponent<TMP_Text>();
                if (_text == null)
                {
                    Debug.LogError("[Tips] 节点「TipBar/TipText」上没有 TMP 文本组件");
                }
            }

            EventDispatcher.AddEventListener<string>(EventName.ShowTipEvent, Show);
        }

        internal void SetBattleLayout(bool spatial)
        {
            ClearPending();
            _battleLayout = spatial;
            if (!_bar) return;
            if (spatial) FitBattleBar();
            else
            {
                _bar.anchoredPosition = _defaultPosition;
                _bar.sizeDelta = _defaultSize;
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_battleLayout && _bar) FitBattleBar();
        }

        private void FitBattleBar()
        {
            // TipsPanel and NormalPanel use the same safe area. Top tools end at 114.
            const float top = 114f;
            const float bottom = TacticalForgeLayout.BattleVerticalInset;
            float available = ((RectTransform)transform).rect.width - 2 * TacticalForgeLayout.BattleSideInset;
            float needed = _text ? _text.GetPreferredValues(_text.text, Mathf.Infinity, Mathf.Infinity).x + 136 : 1020;
            float width = Mathf.Min(available, Mathf.Clamp(needed, 436, 1200));
            _bar.anchoredPosition = new Vector2(0, -(top + bottom) * .5f);
            _bar.sizeDelta = new Vector2(Mathf.Max(1, width), bottom - top);
        }

        // 倒计时只在普通消息空闲时显示，始终使用最新秒数。
        internal void SetCountdown(string message)
        {
            _countdown = message;
            if (!_showing && string.IsNullOrEmpty(message))
            {
                _alpha = _fadeTarget = 0f;
                if (_group) _group.alpha = 0f;
            }
        }

        internal void ClearPending()
        {
            _countdown = null;
            _queue.Clear();
            _showing = false;
            _holdRemain = _alpha = _fadeTarget = 0f;
            if (_group) _group.alpha = 0f;
        }

        private void OnDestroy()
        {
            EventDispatcher.RemoveEventListener<string>(EventName.ShowTipEvent, Show);
        }

        /// <summary>入队一条提示</summary>
        public void Show(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }
            // 队列过长时丢弃最旧的，保证最新提示一定能显示出来
            while (_queue.Count >= 3)
            {
                _queue.Dequeue();
            }
            Tip t = new Tip();
            t.Message = message;
            t.Remain = HoldSec;
            bool warning=Matches(message,"Cannot fully block the path");
            bool failure=warning || Matches(message,"Cannot Build Here") || Matches(message,"Not Buildable Here")
                || Matches(message,"Tower already there") || Matches(message,"Not enough gold, need {0}")
                || Matches(message,"Not enough gold") || Matches(message,"Failed to load tower asset")
                || Matches(message,"Upgrade failed: tower asset missing, gold refunded")
                || Matches(message,"Record could not be saved; retry save");
            t.Color=warning?new Color(1,.86f,.45f):failure?new Color(1,.68f,.44f):new Color(1,.95f,.8f);
            if(failure){_queue.Clear();_showing=false;}
            _queue.Enqueue(t);
        }

        private static bool Matches(string message,string key)
        {
            string prefix=Localization.Get(key)??key;
            int slot=prefix.IndexOf('{');if(slot>=0)prefix=prefix.Substring(0,slot);
            return message.StartsWith(prefix,System.StringComparison.Ordinal);
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (GameClock.IsManualSimulation) return;
#endif
            Advance(Time.unscaledDeltaTime);
        }

        private void SetMessage(string message, Color color)
        {
            if (!_text) return;
            _text.text = message;
            _text.color = color;
            LanguageManager.ApplyFont(_text);
            if (_battleLayout && _bar) FitBattleBar();
        }

        internal void Advance(float dt)
        {
            if (!_showing)
            {
                if (_queue.Count == 0)
                {
                    if (string.IsNullOrEmpty(_countdown)) return;
                    if (_text && _text.text != _countdown)
                        SetMessage(_countdown, new Color(1,.95f,.8f));
                    _alpha = Mathf.MoveTowards(_alpha, 1f, dt / FadeSec);
                    if (_group) _group.alpha = _alpha;
                    return;
                }
                Tip next = _queue.Dequeue();
                SetMessage(next.Message, next.Color);
                _showing = true;
                _fadeTarget = 1f;
                _holdRemain = next.Remain;
            }

            // 淡入保持 → 计时结束后淡出
            if (_holdRemain > 0f)
            {
                _holdRemain -= dt;
                if (_holdRemain <= 0f)
                {
                    _fadeTarget = 0f;
                }
            }

            float step = dt / Mathf.Max(0.01f, FadeSec);
            _alpha = Mathf.MoveTowards(_alpha, _fadeTarget, step);
            if (_group != null)
            {
                _group.alpha = _alpha;
            }

            if (_fadeTarget <= 0f && _alpha <= 0f)
            {
                _showing = false;
            }
        }

        private float _holdRemain;
    }
}
