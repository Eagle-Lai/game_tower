using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>确认弹窗的性质（决定顶部色条与确定按钮的颜色）。</summary>
    public enum ConfirmType
    {
        Info,
        Success,
        Danger,
        Warning
    }

    /// <summary>
    /// 通用二次确认弹窗（UI 补全 C2 / 效果图 22_ConfirmView.svg 右）。
    ///
    /// 【它解决什么问题】改造前"重置存档"是**点一下就真的清了**（`SettingView.OnClickReset` 直接
    /// `ResetAll()`），退出游戏也没有确认。这类不可撤销的操作必须拦一道。
    ///
    /// 【为什么做成静态 Show 而不是让调用方自己 Open + Show】
    ///   调用点关心的是"我要确认一件事"，不是"我要打开某个界面"。
    ///   静态入口把 Open→Show 的样板收在一处，接新调用点只要一行。
    ///
    /// 面板根据本地化正文的实际排版高度调整；图标随提示类型改变，所有内容限制在底板内。
    /// </summary>
    public class ConfirmView : MonoBehaviour
    {
        public const string LogicalName = "ConfirmView";

        private TMP_Text _title;
        private TMP_Text _body;
        private Button _confirmBtn;
        private Button _cancelBtn;
        private TMP_Text _confirmLabel;
        private TMP_Text _cancelLabel;

        private Action _onConfirm;
        private Action _onCancel;

        /// <summary>
        /// 弹一个确认框。<paramref name="onConfirm"/> 在点"确定"后**只执行一次**。
        /// 【prefab 缺失时的行为】记一条明确错误并**不执行** onConfirm ——
        /// 不可撤销的操作宁可"什么都没发生"，也不能在玩家没确认的情况下执行。
        /// </summary>
        public static bool Show(string title, string body, ConfirmType type, Action onConfirm,
            string confirmLabel = "确定", string cancelLabel = "取消", Action onCancel = null)
        {
            ConfirmView view = UIManager.Instance.Open<ConfirmView>(LogicalName, UILayout.NormalPanel);
            if (view == null)
            {
                Debug.LogError("[Confirm] ConfirmView 打开失败（prefab 可能还没生成），已取消本次操作：" + title);
                return false;
            }
            view.Setup(title, body, type, onConfirm, confirmLabel, cancelLabel, onCancel);
            return true;
        }

        private void Awake()
        {
            _title = FindText("Panel/TopBar/BodyTitle");
            _body = FindText("Panel/BodyText");
            _confirmBtn = FindButton("Panel/ConfirmBtn");
            _cancelBtn = FindButton("Panel/CancelBtn");
            _confirmLabel = FindText("Panel/ConfirmBtn/Label");
            _cancelLabel = FindText("Panel/CancelBtn/Label");
            FindButton("Panel/CloseBtn").onClick.AddListener(OnClickCancel);
            if (_confirmBtn != null) _confirmBtn.onClick.AddListener(OnClickConfirm);
            if (_cancelBtn != null) _cancelBtn.onClick.AddListener(OnClickCancel);
            // 点背景 = 取消（与"点右上角关闭"同义；不做成"确定"，避免误触致不可撤销）
            Button bg = FindButton("Bg");
            if (bg != null) bg.onClick.AddListener(OnClickCancel);
        }

        private void Setup(string title, string body, ConfirmType type, Action onConfirm,
            string confirmLabel, string cancelLabel, Action onCancel)
        {
            // 复用中的确认框被其它请求替换时，先收尾旧请求，避免遗留暂停锁。
            CancelPending();
            _onConfirm = onConfirm;
            _onCancel = onCancel;

            SetText(_title, title);
            SetText(_body, body);
            SetText(_confirmLabel, string.IsNullOrEmpty(confirmLabel)
                ? (Localization.Get("OK") ?? "确定") : confirmLabel);
            SetText(_cancelLabel, string.IsNullOrEmpty(cancelLabel)
                ? (Localization.Get("Cancel") ?? "取消") : cancelLabel);

            ArrangeContent(type);
        }

        /// <summary>Shared by runtime and the prefab generator; measures text rather than character count.</summary>
        public void ArrangeContent(ConfirmType type)
        {
            var sign = transform.Find("Panel/Sign");
            var body = transform.Find("Panel/BodyText").GetComponent<TMP_Text>();
            string title = transform.Find("Panel/TopBar/BodyTitle").GetComponent<TMP_Text>().text;
            string symbol = type == ConfirmType.Success ? "check" : type == ConfirmType.Danger ? "lock" :
                type == ConfirmType.Info ? "gear" : title == Localization.Get("Quit Game") ? "quit" :
                title == Localization.Get("Previous Wave") ? "back" : "retry";
            foreach (Transform child in sign) child.gameObject.SetActive(child.name == symbol);
            bool longText = body.text.Length > 115 || body.text.Split('\n').Length > 3;
            sign.gameObject.SetActive(!longText);
            body.rectTransform.anchoredPosition = new Vector2(582,longText ? -277 : -358);
            body.rectTransform.sizeDelta = new Vector2(908,longText ? 321 : 166);
            body.fontSizeMax = longText ? 34 : 45;
            body.fontSizeMin = 19;
        }

        internal static int ClosedFrame { get; private set; } = -1;

        void Update()
        {
            if (BattlePointer.BackPressed) OnClickCancel();
        }

        private void OnClickConfirm()
        {
            if (!BattlePointer.CanActivate || ClosedFrame == Time.frameCount) return;
            ClosedFrame = Time.frameCount;
            // 【为什么要先取出再清空】onConfirm 里可能又打开别的界面/再次弹确认，
            // 不清空的话"连点两次确定"会把回调执行两遍（不可撤销操作执行两次是灾难）。
            Action cb = _onConfirm;
            _onConfirm = null;
            _onCancel = null;
            UIManager.Instance.Close(LogicalName);
            if (cb != null)
            {
                cb();
            }
        }

        private void OnClickCancel()
        {
            if (!BattlePointer.BackPressed && !BattlePointer.CanActivate) return;
            ClosedFrame = Time.frameCount;
            Action cb = _onCancel;
            _onCancel = null;
            _onConfirm = null;
            UIManager.Instance.Close(LogicalName);
            if (cb != null) cb();
        }

        private void OnDisable() { CancelPending(); }

        private void OnDestroy() { CancelPending(); }

        private void CancelPending()
        {
            Action cb = _onCancel;
            _onCancel = null;
            _onConfirm = null;
            if (cb != null) cb();
        }

        private static void SetText(TMP_Text t, string v)
        {
            if (t != null && t.text != v)
            {
                t.text = v;
            }
        }

        private TMP_Text FindText(string path)
        {
            Transform tr = transform.Find(path);
            if (tr == null)
            {
                Debug.LogWarning("[Confirm] 缺少文本节点「" + path + "」");
                return null;
            }
            return tr.GetComponent<TMP_Text>();
        }

        private Button FindButton(string path)
        {
            Transform tr = transform.Find(path);
            if (tr == null)
            {
                Debug.LogWarning("[Confirm] 缺少按钮节点「" + path + "」");
                return null;
            }
            return tr.GetComponent<Button>();
        }
    }
}
