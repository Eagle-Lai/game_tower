using System;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
namespace FTProject.AOT
{
    public static class ModePort
    {
        public static Action<string,Action<bool,string>> Visit;
        public static Action<ModeHub,bool> OpenCodex;
        public static Func<IBattleControls> CreateBattleControls;
        public static bool Busy,Settings,AtModeBoot;
        public static bool Enabled =>
#if FT_CLASSIC_ONLY
            false;
#else
            Array.IndexOf(Environment.GetCommandLineArgs(), "-classic-only") < 0;
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {
            Session++; Visit=null; OpenCodex=null; CreateBattleControls=null;
            Classic=Error=null; Busy=Settings=AtModeBoot=false;
        }
        public static float Volume => PlayerPrefs.GetFloat(Key+"volume",.65f);
        public static float Music => PlayerPrefs.GetFloat(Key+"music",.65f);
        public static float Sfx => PlayerPrefs.GetFloat(Key+"sfx",.8f);
        public static float Output => PlayerPrefs.GetInt(Key+"muted",0)==0?Volume:0;
        public static void Pref(string key,int value){PlayerPrefs.SetInt(Key+key,value);PlayerPrefs.Save();}
        public static long Session;
        public static string Error, Classic;
        public static string Folder => Path.Combine(Application.persistentDataPath, Application.isEditor?"ExpeditionDev":"Expedition","v1");
        public static string Key => Application.isEditor?"FT.Expedition.Dev.":"FT.Expedition.";
        public static Language Locale => (Language)PlayerPrefs.GetInt(Key+"lang",(int)BootLocalization.Current);
        public static void Prepare(GameObject root)
        {
            if (!EventSystem.current)
            {
                root.AddComponent<EventSystem>();
                root.AddComponent<StandaloneInputModule>();
            }
            var cam = root.AddComponent<Camera>();
            root.tag="MainCamera";
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.045f,.115f,.12f);
            cam.orthographic=true;
            root.AddComponent<AudioListener>();
        }
    }

    public sealed class ModeHub : MonoBehaviour
    {
        public Font font,bodyFont;
        public Texture2D[] art;
        ModeSkin skin;
        const int HomeControlCount=7;
        bool quit,classic;
        string progress;
        void Awake()
        {
            ModePort.Prepare(gameObject);
            skin=new ModeSkin(art,font,bodyFont);
            if(ModePort.Classic==null&&PlayerPrefs.HasKey(ModePort.Key+"campaignSummary"))
                ModePort.Classic=PlayerPrefs.GetString(ModePort.Key+"campaignSummary");
            try
            {
                var file=Path.Combine(ModePort.Folder,"summary.txt");
                if (File.Exists(file)) progress=File.ReadAllText(file);
            }
            catch { progress="…"; }
        }
        bool navigating;
        int focus;
        void Back()
        {
            if(classic){classic=false;focus=1;}
            else {quit=!quit;focus=quit?0:HomeControlCount-1;}
        }
        void Update()
        {
            if(ModePort.Busy)return;
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetMouseButtonDown(1)){Back();return;}
            if(Input.GetMouseButtonDown(0))navigating=false;
            int total=quit||classic?4:HomeControlCount;
            if(Input.GetKeyDown(KeyCode.Tab))
            {
                int step=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)?-1:1;
                focus=navigating?(focus+total+step)%total:0;
                navigating=true;
            }
        }
        int order;
        bool Hit(Rect rect)
        {
            int index=order++;
            if(ModePort.Busy)return false;
            if(navigating&&index==focus)
            {
                ModeSkin.Solid(new Rect(rect.x+15,rect.yMax-7,rect.width-30,4),skin.parchment);
                if(Event.current.type==EventType.KeyDown&&(Event.current.keyCode==KeyCode.Return||Event.current.keyCode==KeyCode.KeypadEnter))
                {Event.current.Use();return true;}
            }
            return GUI.Button(rect,"",GUIStyle.none);
        }
        string L(string zh,string en,string tw) => ModePort.Locale==Language.English?en:ModePort.Locale==Language.ChineseTraditional?tw:zh;
        bool ConfirmButton(Rect r,string label)
        {
            skin.Control(r,true);
            skin.Text(ModeSkin.Inset(r,9),label,28,skin.parchment);
            return Hit(r);
        }
        void OnDestroy()=>skin?.Release();
        void VisitExpedition(bool settings=false)
        {
            ModePort.Settings=settings;
            ModePort.Visit?.Invoke("Expedition",null);
        }
        void CodexButton(float x,bool towers)
        {
            var rect=new Rect(x,655,229,64);
            var title=towers?L("防御塔图鉴","Tower Codex","防禦塔圖鑑"):L("怪物图鉴","Monster Codex","怪物圖鑑");
            skin.Box(rect,0xffcf70,0x155e52,0x053832,32,3);
            skin.Badge(new Rect(x+16,rect.y+7,50,50),towers?21:20);
            skin.Text(new Rect(x+67,rect.y+6,145,52),title,25,skin.parchment,TextAnchor.MiddleCenter,true);
            if(Hit(rect))ModePort.OpenCodex?.Invoke(this,towers);
        }
        void OnGUI()
        {
            if(Event.current.type==EventType.Layout)return;
            order=0;
            var safe=Screen.safeArea;
            float scale=Mathf.Min(safe.width/1440,safe.height/810);
            if(scale<=0)return;
            var bg=skin.Sheet(5);
            var area=new Rect(0,0,Screen.width,Screen.height);
            if(bg)GUI.DrawTexture(area,bg,ScaleMode.ScaleAndCrop);
            ModeSkin.Solid(area,new Color(.018f,.079f,.073f,quit||classic?.68f:0f));
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(safe.center.x-720*scale,Screen.height-safe.center.y-405*scale),Quaternion.identity,Vector3.one*scale);
            if(quit||classic)
            {
                skin.FullImage(10,new Rect(282,181,876,471));
                skin.Roof(new Rect(540,126,360,118),quit?L("退出游戏","Exit game","退出遊戲"):L("经典战役","Classic campaign","經典戰役"),31);
                if(quit)skin.Text(new Rect(359,286,722,151),L("确定退出游戏吗？","Leave the game?","確定離開遊戲嗎？"),29,skin.ink);
                else
                {
                    skin.FullImage(8,new Rect(393,284,274,189),ScaleMode.ScaleToFit);
                    skin.Text(new Rect(682,293,392,59),L("原有 30 关  ·  每关 25 波","30 stages  ·  25 waves each","原有 30 關  ·  每關 25 波"),26,skin.ink,TextAnchor.MiddleLeft,true);
                    skin.Text(new Rect(682,357,388,104),L("保留原选关、布阵、重试与回退。\n经典进度与远征分别保存。","Continue your campaign with its original progress, retries and checkpoints.","保留原選關、布陣、重試與回退。\n經典進度與遠征分別儲存。"),21,skin.ink,TextAnchor.MiddleLeft);
                }
                var cancel=new Rect(505,526,166,64);
                skin.Control(cancel,false,true,true);
                skin.Text(cancel,L("取消","Cancel","取消"),24,skin.ink);
                if(Hit(cancel))Back();
                if(ConfirmButton(new Rect(688,526,245,64),quit?L("退出","Exit","退出"):L("进入经典","Enter classic","進入經典")))
                {
                    if(quit){quit=false;Application.Quit();}
                    else ModePort.Visit?.Invoke("Main",null);
                }
                var close=new Rect(1083,219,45,45);
                skin.Badge(close,4);
                if(Hit(close))Back();
            }
            else
            {
                if(ModePort.Locale==Language.English)
                    skin.Roof(new Rect(744,70,606,210),"FREEDOM TOWER",38);
                else skin.FullImage(9,new Rect(758,84,580,193),ScaleMode.ScaleToFit);
                var expedition=new Rect(809,292,477,100);
                var campaign=new Rect(809,412,477,100);
                var guard=new Rect(809,532,477,100);
                bool active=!string.IsNullOrEmpty(progress)&&progress!="…";
                string summary=active?L("继续 · ","Resume · ","繼續 · ")+progress.Replace("CH ",L("章节 ","Chapter ","章節 ")):L("三章远征　·　每关十波","3 chapters  ·  10 waves per stage","三章遠征　·　每關十波");
                skin.Hero(expedition,ModeSkin.ButtonStyle.Red,L("松风远征","Songfeng Expedition","松風遠征"),summary);
                skin.Hero(campaign,ModeSkin.ButtonStyle.Jade,L("经典战役","Classic campaign","經典戰役"),ModePort.Classic??L("原有进度保留　·　每关二十五波","Progress retained  ·  25 waves per stage","原有進度保留　·　每關二十五波"));
                skin.Hero(guard,ModeSkin.ButtonStyle.Cream,L("五路守城","Courtyard Defense","五路守城"),
                    L("随机召唤　·　合并升级　·　坚守十波","Summon · Merge · Defend 10 waves","隨機召喚　·　合併升級　·　堅守十波"));
                if(Hit(expedition))VisitExpedition();
                if(Hit(campaign)){classic=true;focus=0;}
                if(Hit(guard))ModePort.Visit?.Invoke("CourtyardGuard",null);
                CodexButton(809,true);
                CodexButton(1057,false);
                var gear=new Rect(1342,26,66,66);
                skin.Badge(gear,5);
                if(Hit(gear))VisitExpedition(true);
            }
            var back=new Rect(22,16,115,54);
            skin.Back(back,L("← 返回","← Back","← 返回"));
            if(Hit(back))Back();
            if(ModePort.Busy||ModePort.Error!=null)
            {
                var r=new Rect(200,729,1040,63);skin.Card(r);
                skin.Text(r,ModePort.Busy?L("正在进入…","Loading…","正在進入…"):
                    L("未能进入，请重试或选择其他模式。","Could not load. Retry or choose another mode.","未能進入，請重試或選擇其他模式。")+"  "+ModePort.Error.Split(' ')[0],22,skin.parchment);
            }
            GUI.matrix=old;
        }
    }
}
