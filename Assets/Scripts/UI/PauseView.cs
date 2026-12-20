using FTProject.AOT;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    public class PauseView : BattlePanel
    {
        public const string LogicalName = "PauseView";
        Button resume, restart, quit;
        TMP_Text title;

        void Awake()
        {
            title = Label("Panel/Title");
            resume = Bind("Panel/ResumeBtn", h => h.resume?.Invoke());
            restart = Bind("Panel/RestartBtn", h => h.reset?.Invoke());
            Bind("Panel/SettingsBtn", h => h.settings?.Invoke());
            quit = Bind("Panel/QuitBtn", h => h.leave?.Invoke());
        }

        protected override void Render(BattleHud hud)
        {
            title.text = Localization.Get("Game Paused") ?? "暂停";
            // 玩家已经暂停时，退出菜单只会返回战场。继续战斗仍由战场按钮决定。
            resume.GetComponentInChildren<TMP_Text>().text = hud.paused
                ? Localization.Get("Back") ?? "返回" : Localization.Get("Continue") ?? "继续";
            LanguageManager.ApplyFont(title);
            restart.interactable = hud.reset != null;
            if (!string.IsNullOrEmpty(hud.leaveLabel)) quit.GetComponentInChildren<TMP_Text>().text = hud.leaveLabel;
        }
    }
}
