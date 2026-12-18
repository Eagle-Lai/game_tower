using FTProject.AOT;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    public class PauseView : BattlePanel
    {
        public const string LogicalName = "PauseView";
        Button restart, quit;
        TMP_Text title;

        void Awake()
        {
            title = Label("Panel/Title");
            Bind("Panel/ResumeBtn", h => h.resume?.Invoke());
            restart = Bind("Panel/RestartBtn", h => h.reset?.Invoke());
            Bind("Panel/SettingsBtn", h => h.settings?.Invoke());
            quit = Bind("Panel/QuitBtn", h => h.leave?.Invoke());
        }

        protected override void Render(BattleHud hud)
        {
            title.text = hud.paused ? Localization.Get("Game Paused") ?? "暂停" : Localization.Get("Menu") ?? "菜单";
            LanguageManager.ApplyFont(title);
            restart.interactable = hud.reset != null;
            if (!string.IsNullOrEmpty(hud.leaveLabel)) quit.GetComponentInChildren<TMP_Text>().text = hud.leaveLabel;
        }
    }
}
