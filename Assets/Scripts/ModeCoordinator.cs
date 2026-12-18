using System;
using UnityEngine;
using UnityEngine.UI;
using FTProject.AOT;

namespace FTProject
{
    internal static class ModeCoordinator
    {
        // Mode names select a rules controller. Only Main owns the battle camera and HUD.
        internal static GameObject PendingMode { get; private set; }

        public static bool Enabled => ModePort.Enabled;
        static void BindPorts()
        {
            ModePort.Visit = Visit;
            ModePort.OpenCodex = OpenHubCodex;
        }

        public static void Boot(Action<bool,string> finish)
        {
            BindPorts();
#if UNITY_EDITOR
            if (SaveStorageFactory.TestContextId == "SongfengClassicPreview") SaveStorageFactory.TestContextId = null;
#endif
            ModePort.Classic = null;
            ModePort.Busy = false;
            ModePort.Error = null;
            if (!Enabled) Visit("Main",finish);
            else Visit("ModeHub",(ok,error) =>
            {
                if (ok) finish(true,null);
                else
                {
                    Debug.LogWarning("E-HUB "+error+" — loading Main");
                    Visit("Main",finish);
                }
            });
        }

        // The hub has an EventSystem but no classic Launcher or UI canvas.
        // Load the catalogue on demand without opening a campaign save.
        static void OpenHubCodex(ModeHub hub, bool towers)
        {
            if (ModePort.Busy || !hub) return;
            var ticket = ++ModePort.Session;
            ModePort.Busy = true;
            ModePort.Error = null;
            void Failed(Exception error)
            {
                ModePort.Busy = false;
                ModePort.Error = "E-CODEX";
                Debug.LogException(error);
            }
            try
            {
                Configs.LoadAsync(ok =>
                {
                    if (ticket != ModePort.Session) return;
                    ModePort.Busy = false;
                    if (!hub) return;
                    if (!ok) { ModePort.Error = "E-CONFIG"; return; }
                    try
                    {
                        if (!LanguageManager.IsReady || LanguageManager.Current != ModePort.Locale)
                            LanguageManager.InitializeForLanguage(ModePort.Locale);
                        EnsureHubCanvas();
                        if (CodexView.Open(towers, () => { if (hub) hub.enabled = true; }))
                            hub.enabled = false;
                        else ModePort.Error = "E-CODEX";
                    }
                    catch (Exception error) { Failed(error); }
                });
            }
            catch (Exception error) { Failed(error); }
        }

        static void EnsureHubCanvas()
        {
            if (GameObject.FindGameObjectWithTag("UICanvas")) return;
            var root = new GameObject("UICanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.tag = "UICanvas";
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            // UIManager fits this layer to the safe area when it first opens a page.
            new GameObject(nameof(UILayout.NormalPanel), typeof(RectTransform)).transform.SetParent(root.transform, false);
        }

        static void Visit(string mode, Action<bool,string> done)
        {
            if (ModePort.Busy) return;
            var ticket = ++ModePort.Session;
            ModePort.Busy = true;
            ModePort.Error = null;
            var classic = Launcher.Instance;
            bool suspend = classic && classic.gameObject.activeSelf && mode != "Main";
            bool settled = false;
            void Complete(bool ok,string error)
            {
                if (settled || ticket != ModePort.Session) return;
                settled = true;
                PendingMode = null;
                ModePort.Busy = false;
                if (ok)
                {
                    GameClock.SetPaused(false);
                    GameClock.SetBackground(false);
                    GameClock.Reset();
                    AudioListener.pause = false;
                    if (suspend)
                    {
                        UIManager.Instance.OnDestroy();
                        TimerManager.Instance.ClearAll();
                        classic.gameObject.SetActive(false);
                        if (Reporter.Instance) Reporter.Instance.gameObject.SetActive(false);
                        if (AudioRuntime.Current) AudioRuntime.Current.gameObject.SetActive(false);
                    }
                    if (mode == "Main")
                    {
                        if (Reporter.Instance) Reporter.Instance.gameObject.SetActive(true);
                        if (AudioRuntime.Current) AudioRuntime.Current.gameObject.SetActive(true);
                    }
                    if (mode == "ModeHub" && BootReleaseStore.Selected != null)
                        try { BootReleaseStore.Commit(); } catch { ModePort.Error = "E-RELEASE"; }
                }
                else ModePort.Error = "E-SCENE " + mode + " " + error;
                done?.Invoke(ok,error);
            }
            try
            {
#if UNITY_EDITOR
                if (mode=="Main" && Enabled && string.IsNullOrEmpty(SaveStorageFactory.ActiveTestContextId))
                    SaveStorageFactory.TestContextId = "SongfengClassicPreview";
#endif
                if (suspend)
                {
                    if (AudioRuntime.Current) AudioRuntime.Current.FlushSettings();
                    SaveManager.Instance.FlushForModeChange();
                    var preferences = AudioPreferences.Normalize(SaveManager.Instance.Settings.audio);
                    PlayerPrefs.SetFloat(ModePort.Key+"volume",preferences.master);
                    PlayerPrefs.SetFloat(ModePort.Key+"music",preferences.music);
                    PlayerPrefs.SetFloat(ModePort.Key+"sfx",preferences.sfx);
                    PlayerPrefs.SetInt(ModePort.Key+"muted",preferences.muted?1:0);
                    ModePort.Pref("lang",(int)LanguageManager.Current);
                    RememberCampaign();
                }
                if (mode == "Expedition" && Type.GetType("Songfeng.ExpeditionView, FTProject.Expedition.Client", false) == null)
                {
                    Complete(false, "E-MODULE");
                    return;
                }
                if (mode == "Expedition" || mode == "CourtyardGuard")
                {
                    Configs.LoadAsync(ok =>
                    {
                        if (ticket != ModePort.Session || settled) return;
                        if (!ok) { Complete(false, "E-CONFIG"); return; }
                        try
                        {
                            LanguageManager.InitializeForLanguage(ModePort.Locale);
                            PendingMode = ResLoader.Instance.Load<GameObject>(mode + "Mode");
                            if (!PendingMode) { Complete(false, "E-MODULE"); return; }
                            LoadScene();
                        }
                        catch (Exception e) { Complete(false, e.Message); }
                    });
                }
                else if (mode == "Main" || mode == "ModeHub") LoadScene();
                else Complete(false, "E-MODULE");
            }
            catch (Exception e) { Complete(false,e.Message); }

            void LoadScene()
            {
                // 玩法名只用于选择控制器，场景路径只区分模式首页和共用战场。
                string path = mode == "ModeHub" ? "Assets/Scenes/ModeHub.unity" : "Assets/Scenes/Main.unity";
#if UNITY_EDITOR
                if (ResLoader.Instance is EditorResLoader)
                {
                    var operation = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                        new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                    if (operation == null) Complete(false, "E-EDITOR-SCENE");
                    else operation.completed += _ => Complete(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == path, "E-ACTIVE");
                    return;
                }
#endif
                ResLoader.Instance.LoadSceneAsync(path, Complete);
            }
        }

        // The classic service owns its settings. Only explicit user changes cross this boundary.
        internal static void ApplyPreferences()
        {
            if (!Enabled || ModePort.Visit == null) return;
            string key = ModePort.Key;
            if (PlayerPrefs.GetInt(key+"pendingLang",0) != 0)
            {
                LanguageManager.SetLanguage(ModePort.Locale);
                ModePort.Pref("pendingLang",0);
            }
            if (PlayerPrefs.GetInt(key+"pendingAudio",0) != 0)
            {
                var audio = AudioPreferences.Normalize(SaveManager.Instance.Settings.audio);
                if (PlayerPrefs.HasKey(key+"volume")) audio.master = ModePort.Volume;
                if (PlayerPrefs.HasKey(key+"music")) audio.music = ModePort.Music;
                if (PlayerPrefs.HasKey(key+"sfx")) audio.sfx = ModePort.Sfx;
                if (PlayerPrefs.HasKey(key+"muted")) audio.muted = PlayerPrefs.GetInt(key+"muted") != 0;
                SaveManager.Instance.SetAudioPreferences(audio);
                if (SaveManager.Instance.SaveAudioSettings()) ModePort.Pref("pendingAudio",0);
            }
        }

        static void RememberCampaign()
        {
            ModePort.Classic = SaveManager.Instance.ClearedCount + "/30  ★ " + SaveManager.Instance.TotalStars;
            if (!ModePort.AtModeBoot) return;
            PlayerPrefs.SetString(ModePort.Key+"campaignSummary", ModePort.Classic);
            PlayerPrefs.Save();
        }

        public static void BindMenu(MainMenuView menu)
        {
            if (!Enabled) return;
            if (ModePort.Visit == null) BindPorts();
            RememberCampaign();
            var button = menu.transform.Find("ModeHome");
            string label = LanguageManager.Current == Language.English ? "← Modes" :
                LanguageManager.Current == Language.ChineseTraditional ? "← 返回首頁" : "← 返回首页";
            if (button)
            {
                var text = button.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                if (text) { LanguageManager.ApplyFont(text); text.text=label; }
                return;
            }
            var go = new GameObject("ModeHome", typeof(RectTransform),typeof(Image),typeof(Button));
            go.transform.SetParent(menu.transform,false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(22,-16);
            rect.sizeDelta = new Vector2(168,56);
            go.GetComponent<Image>().color = new Color(.04f,.24f,.23f,.96f);
            var t = new GameObject("Label",typeof(RectTransform),typeof(TMPro.TextMeshProUGUI)).GetComponent<TMPro.TextMeshProUGUI>();
            t.transform.SetParent(rect,false);
            t.rectTransform.sizeDelta = rect.sizeDelta;
            t.fontSize = 24;
            t.alignment = TMPro.TextAlignmentOptions.Center;
            LanguageManager.ApplyFont(t);
            t.text = label;
            go.GetComponent<Button>().onClick.AddListener(() =>
                Visit("ModeHub",(ok,error)=> { if (!ok && t) t.text=LanguageManager.Current==Language.English?"Retry":
                        LanguageManager.Current==Language.ChineseTraditional?"重試":"重试"; }));
        }
    }
}
