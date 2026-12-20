using System;
using FTProject.AOT;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>战斗弹窗只读取当前战场提供的状态，操作交还给对应玩法。</summary>
    public abstract class BattlePanel : MonoBehaviour
    {
        protected BattleHud Mode { get; private set; }
        int lastClick = -1;

        internal void BindMode(BattleHud hud)
        {
            Mode = hud;
            Render(hud);
        }

        protected abstract void Render(BattleHud hud);

        protected TMP_Text Label(string path) => transform.Find(path).GetComponent<TMP_Text>();

        protected Button Bind(string path, Action<BattleHud> action)
        {
            var button = transform.Find(path).GetComponent<Button>();
            button.onClick.AddListener(() =>
            {
                if (Mode == null || !BattlePointer.CanActivate || ModePort.Busy || lastClick == Time.frameCount ||
                    ConfirmView.ClosedFrame == Time.frameCount || UIManager.Instance.IsOpen(ConfirmView.LogicalName) ||
                    UIManager.Instance.IsOpen(SettingView.LogicalName) ||
                    Mode.showSale && !(this is SellConfirmView) || Mode.showMenu && !(this is PauseView)) return;
                lastClick = Time.frameCount;
                action(Mode);
            });
            return button;
        }
    }
}
