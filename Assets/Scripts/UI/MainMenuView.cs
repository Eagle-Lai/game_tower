using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>经典战役主菜单。选关、图鉴与设置由 GameFlowManager 处理。</summary>
    public class MainMenuView : MonoBehaviour
    {
        public const string LogicalName = "MainMenuView";
        private TMP_Text _starText;
        private TMP_Text _clearText;

        private void Awake()
        {
            _starText = FindText("Panel/StatBg/StarText");
            _clearText = FindText("Panel/StatBg/ClearText");
            FindButton("Panel/StartBtn")?.onClick.AddListener(OnClickStart);
            FindButton("Panel/CodexBtn")?.onClick.AddListener(OnClickCodex);
            FindButton("Panel/MonsterCodexBtn")?.onClick.AddListener(OnClickMonsterCodex);
            FindButton("Panel/SettingBtn")?.onClick.AddListener(OnClickSetting);
            FindButton("Panel/QuitBtn")?.onClick.AddListener(OnClickQuit);
            SetText(FindText("Panel/Version"), VersionInfo.BuildDisplayVersion());
        }

        private void OnEnable()
        {
            EventDispatcher.AddEventListener<int>(EventName.LanguageChangedEvent, OnLanguageChanged);
            RefreshMenu();
        }

        private void OnDisable()
        {
            EventDispatcher.RemoveEventListener<int>(EventName.LanguageChangedEvent, OnLanguageChanged);
        }

        private void OnLanguageChanged(int lang) => RefreshMenu();

        private void RefreshMenu()
        {
            SongfengLayout.Brand(transform, LanguageManager.Current);
            int totalLevels = Configs.LevelTable != null && Configs.LevelTable.DataList != null
                ? Configs.LevelTable.DataList.Count
                : 0;
            SaveManager sm = SaveManager.Instance;
            if (sm != null)
            {
                SetText(_starText, string.Format("{0}/{1}", sm.TotalStars, totalLevels * SaveManager.MaxStars));
                SetText(_clearText, Localization.Get("Cleared {0}/{1}", sm.ClearedCount, totalLevels)
                    ?? string.Format("已通关 {0}/{1}", sm.ClearedCount, totalLevels));
            }
            else
            {
                SetText(_starText, string.Format("0/{0}", totalLevels * SaveManager.MaxStars));
                SetText(_clearText, Localization.Get("Cleared {0}/{1}", 0, totalLevels)
                    ?? string.Format("已通关 0/{0}", totalLevels));
            }

            // 字体跟随语言（这两行是手动拼写的文本，不在 TextLocalizer 管辖内）
            LanguageManager.ApplyFont(_starText);
            LanguageManager.ApplyFont(_clearText);
            ModeCoordinator.BindMenu(this);
        }

        private void OnClickStart()
        {
            EventDispatcher.TriggerEvent(EventName.StartGameRequestEvent);
        }

        private void OnClickCodex()
        {
            // 参数 true = 塔图鉴；怪物图鉴用 false（同一事件，少一个事件名）
            EventDispatcher.TriggerEvent<bool>(EventName.OpenCodexRequestEvent, true);
        }

        private void OnClickMonsterCodex()
        {
            EventDispatcher.TriggerEvent<bool>(EventName.OpenCodexRequestEvent, false);
        }

        private void OnClickSetting()
        {
            EventDispatcher.TriggerEvent(EventName.OpenSettingsRequestEvent);
        }

        private void OnClickQuit()
        {
            // 退出是"不可撤销"的（对玩家来说等于关掉游戏），必须先确认
            ConfirmView.Show(
                Localization.Get("Quit Game") ?? "退出游戏",
                Localization.Get("Are you sure you want to quit?") ?? "确定要退出游戏吗？",
                ConfirmType.Warning, DoQuit,
                Localization.Get("Quit") ?? "退出",
                Localization.Get("Cancel") ?? "取消");
        }

        private static void DoQuit()
        {
#if UNITY_EDITOR
            // 编辑器里 Application.Quit() 没有任何效果，会让人以为按钮坏了
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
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
                Debug.LogWarning("[MainMenu] 缺少文本节点「" + path + "」");
                return null;
            }
            return tr.GetComponent<TMP_Text>();
        }

        private Button FindButton(string path)
        {
            Transform tr = transform.Find(path);
            if (tr == null)
            {
                Debug.LogWarning("[MainMenu] 缺少按钮节点「" + path + "」");
                return null;
            }
            return tr.GetComponent<Button>();
        }
    }
}
