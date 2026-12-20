using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>
    /// 关卡结算弹窗（通关 / 失败）。
    ///
    /// ==================================================================
    /// 【为什么会有这个文件：原来根本没有"通关弹窗"】
    ///   GameFlowManager 在全部回合结束后只做了三件事：写档、触发 LevelClearEvent、
    ///   弹一条 Tips 文字。而 **LevelClearEvent 在全工程没有任何监听者** ——
    ///   事件空放，玩家自然看不到任何"通关完成"的界面。
    ///   本类就是那个缺失的接收端，改由 GameFlowManager 在 OnGameOver 里打开并 Show()。
    ///
    /// 【为什么星级要在这里显示两遍（本次 / 历史最高）】
    ///   "这个成绩好不好"只有跟自己的历史比才有意义。存档里的星级是**只升不降**的合并值，
    ///   所以如果把"本次所得"和"存档里的值"当成一回事：
    ///     · 玩家第二次打出 1 星时，界面会显示 3 星（历史最高）→ 看起来像"这次打得很好"；
    ///     · 再配上"新纪录"提示就会自相矛盾。
    ///   因此 LevelClearInfo 里同时带 stars（本次）与 previousBest（本局之前的最好成绩），
    ///   两行分开展示，谁也不冒充谁。
    ///
    /// 【本类不做的事】不改任何游戏数值、不直接碰存档 —— 统计与落库都在 GameFlowManager
    ///   与 SaveManager 里完成，本类只负责"把已经算好的结果画出来"并发事件。
    ///   这样结算逻辑无论怎么改，都不会因为界面被销毁/复用而算错。
    /// ==================================================================
    /// </summary>
    public class LevelClearView : MonoBehaviour
    {
        public const string LogicalName = "LevelClearView";

        private Button _retryBtn;
        private TMP_Text _retryLabel;
        private Button _selectBtn;

        /// <summary>当前展示的结算数据。按钮回调要用到 nextLevelId / hasNext。</summary>
        private LevelClearInfo _info;
        private bool _saving;

        private void Awake()
        {
            BindNodes();
        }

        private void OnEnable()
        {
            EventDispatcher.AddEventListener<int>(EventName.LanguageChangedEvent, OnLanguageChanged);
        }

        private void OnDisable()
        {
            GameAudio.CancelRating();
            EventDispatcher.RemoveEventListener<int>(EventName.LanguageChangedEvent, OnLanguageChanged);
            StopAllCoroutines();
            _saving = false;
        }

        private void OnLanguageChanged(int language)
        {
            if (_info != null) Show(_info);
        }

        private void BindNodes()
        {
            var next = FindButton("Panel/NextBtn");
            if (next != null) next.onClick.AddListener(OnClickNext);
            FindButton("Panel/CloseBtn").onClick.AddListener(OnClickSelect);
            _retryBtn = FindButton("Panel/RetryBtn");
            _retryLabel = FindText("Panel/RetryBtn/Label");
            _selectBtn = FindButton("Panel/SelectBtn");

            if (_retryBtn != null) _retryBtn.onClick.AddListener(OnClickRetry);
            if (_selectBtn != null) _selectBtn.onClick.AddListener(OnClickSelect);

            // 【为什么 Bg 不绑"点击关闭"】其它对话框（设置/暂停/选关）点背景即关闭是合理的，
            //   它们随时能再开；但结算弹窗是一个**终结状态**，随手点掉之后玩家会卡在
            //   "关卡已结束、却没有任何入口推进"的死角里（只剩暂停键可走）。
            //   所以这里刻意留空：Bg 仍然吞掉点击（挡住下面的 HUD），但必须明确点一个按钮。
            //   注意：prefab 里 Bg 自带 Button 组件（CreateDialogShell 统一给的），只是没接回调。
        }

        /// <summary>
        /// 用一局结算数据刷新弹窗。由 GameFlowManager 在打开界面后立刻调用。
        /// 【为什么不是 OnEnable 里自己算】界面不该知道存档与流程的存在 ——
        ///   否则它被复用（对象池）时算出来的可能是上一局的结果。
        /// </summary>
        public void Show(LevelClearInfo info)
        {
            _info = info;
            if (info == null)
            {
                return;
            }

            Render(info,Localization.Get);
        }

        public void Render(LevelClearInfo info, System.Func<string,string> translate)
        {
            string Tr(string key) => translate(key) ?? key;
            var panel=transform.Find("Panel");
            void Label(string path,string value)
            {
                var text=panel.Find(path).GetComponent<TMP_Text>();
                SetText(text,value);
                if (Application.isPlaying) LanguageManager.ApplyFont(text);
            }
            void Place(string path,float x,float y) =>
                ((RectTransform)panel.Find(path)).anchoredPosition=new Vector2(x,-y);
            bool won=info.victory;
            bool next=won && info.progressSaved && !info.savePending && info.hasNext && info.nextLevelId>0;
            Label("Title",Tr(won?"Victory":"Defense Failed"));
            Label("Victory/Message",Tr("Stage clear!"));
            panel.Find("Victory").gameObject.SetActive(won);
            panel.Find("Defeat").gameObject.SetActive(!won);
            panel.Find("StarRow").gameObject.SetActive(won);
            for (int i=0;i<SaveManager.MaxStars;i++)
                panel.Find("StarRow/Star"+i).GetComponent<Image>().color=i<info.stars
                    ? Color.white : new Color(.52f,.47f,.4f,.45f);
            Place("Stage",820,won?283:432);
            Place("LevelName",820,won?281:430);
            Label("LevelName",string.Format(Tr("Level {0}"),info.levelId));
            string best = string.Format(Tr("Best stars: {0}/5"), info.previousBest);
            if (won && info.progressSaved && !info.savePending && info.newRecord && info.stars > info.previousBest)
                best += "  →  " + info.stars + "/" + SaveManager.MaxStars;
            Label("StarDetail", best);
            panel.Find("RecordTip").gameObject.SetActive(info.savePending || _saving || (won && info.progressSaved && info.newRecord));
            Label("RecordTip",Tr(_saving?"Saving...":info.savePending?"Record could not be saved; retry save":"New record!"));

            string[] labels={"HP left","Kills","Leaks","Battle time","Total time"};
            string[] values={info.hp+"/"+info.maxHp,info.killed.ToString(),info.leaked.ToString(),
                SaveManager.FormatPreciseTime(info.combatTimeMs),SaveManager.FormatPreciseTime(info.levelTimeMs)};
            for (int i=0;i<labels.Length;i++) Label("Result"+i+"/Value",Tr(labels[i])+"  "+values[i]);
            Label("RatingContext",info.bossLeaked>0 ? string.Format(Tr("Boss leaks {0}"),info.bossLeaked) : string.Empty);

            // Saving failures retain the explicit retry path. A close action uses the same guard as level selection.
            panel.Find("NextBtn").gameObject.SetActive(next);
            panel.Find("RetryBtn/Primary").gameObject.SetActive(!next);
            Place("SelectBtn",next?366.5f:581,843);
            Place("RetryBtn",next?819.5f:1059,843);
            Label("NextBtn/Label",Tr("Next Level"));
            Label("RetryBtn/Label",Tr(info.savePending?"Retry Save":won?"Replay":"Try Again"));
            Label("SelectBtn/Label",Tr("Back to map"));
            foreach(string path in new[]{"RetryBtn","SelectBtn","CloseBtn"})
                panel.Find(path).GetComponent<Button>().interactable=!_saving;
        }

        // ------------------------------------------------------------------
        // 交互 → 事件（真正的跳转由 GameFlowManager 执行，见其事件监听）
        // ------------------------------------------------------------------

        private void OnClickNext()
        {
            if (_info == null || !_info.victory || !_info.progressSaved || _info.savePending
                || !_info.hasNext || _info.nextLevelId <= 0)
            {
                return;
            }
            // 复用「选择关卡」请求，让下一关和玩家手点关卡走**同一条**入口（StartLevel），
            // 否则两套启动路径迟早分叉。
            EventDispatcher.TriggerEvent<int>(EventName.SelectLevelRequestEvent, _info.nextLevelId);
        }

        private void OnClickRetry()
        {
            if (_info != null && _info.savePending)
            {
                if (!_saving) StartCoroutine(RetrySave());
                return;
            }
            if (BattlePointer.CanActivate) CampaignBattleHud.Confirm("Restart Level", "Restart this level?", EventName.RestartLevelRequestEvent);
        }

        private void OnClickSelect()
        {
            if (_info == null || _saving) return;
            if (_info.savePending)
            {
                ConfirmView.Show(Localization.Get("Retry Save") ?? "Retry Save",
                    Localization.Get("Record could not be saved; retry save") ?? "Record could not be saved; retry save",
                    ConfirmType.Warning, OnClickRetry,
                    Localization.Get("Retry Save") ?? "Retry Save", Localization.Get("Cancel") ?? "Cancel");
                return;
            }
            if (BattlePointer.CanActivate) CampaignBattleHud.Confirm("Back to Levels", "Leave this battle?", EventName.QuitToSelectRequestEvent);
        }
        private System.Collections.IEnumerator RetrySave()
        {
            _saving=true;_retryBtn.interactable=false;_selectBtn.interactable=false;
            Show(_info);
            SetText(_retryLabel,Localization.Get("Saving...")??"Saving...");
            yield return null;
            if(GameFlowManager.Instance!=null)GameFlowManager.Instance.RetryPendingClearSave();
            _saving=false;Show(_info);
        }

        // ------------------------------------------------------------------
        // 节点查找（与 SettingView / PauseView 同口径：缺节点只警告、不阻断）
        // ------------------------------------------------------------------

        private TMP_Text FindText(string path)
        {
            Transform tr = transform.Find(path);
            if (tr == null)
            {
                Debug.LogWarning("[Clear] 缺少文本节点「" + path + "」");
                return null;
            }
            return tr.GetComponent<TMP_Text>();
        }

        private Button FindButton(string path)
        {
            Transform tr = transform.Find(path);
            if (tr == null)
            {
                Debug.LogWarning("[Clear] 缺少按钮节点「" + path + "」");
                return null;
            }
            return tr.GetComponent<Button>();
        }

        private static void SetText(TMP_Text t, string v)
        {
            if (t != null)
            {
                if (t.text != v) t.text = v;
                LanguageManager.ApplyFont(t);
            }
        }
    }
}
