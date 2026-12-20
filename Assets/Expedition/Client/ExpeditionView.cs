using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using Newtonsoft.Json;
using UnityEngine;
using FTProject.AOT;
namespace Songfeng
{
public sealed partial class ExpeditionView : MonoBehaviour
{
    public Font font,bodyFont;
    public Texture2D[] art;
    ModeSkin skin;
    public Texture2D scroll;
    public TextAsset table,manifest,towerInfo,bulletData;
    Catalog book;
    ExpeditionStore main,store;
    Game game=>store?.Game;
    Run run=>game?.r;
    Archive profile=>main.Game.profile;
    readonly List<int> stack=new List<int>{2};
    int page=>stack[stack.Count-1];
    bool Field=>run!=null&&run.map!=null&&game.map!=null&&stack[0]==6;
    // 详情、出售确认与经典战役一致，只遮挡输入。其他页面各自持有临时停表。
    bool OnBattlePage=>page==6||page==7||page==8;
    bool TimeHeld=>quickPause||!OnBattlePage||background||controls.Confirming||store.Locked;
    int difficulty=1,landmark=1,talent=5,chosenRoute,tab,index,historyIndex,reviewIndex,practiceIndex;
    string fatal,notice,search="",detail,practiceMap;
    string Talent=>Catalog.Talents[talent-5];
    readonly List<string> choices=new List<string>{"GA","GL","FL"};
    bool background,effects,ranges=true;
    readonly FTProject.BattleClock battleClock=new FTProject.BattleClock();
    WaveDraft timedChoice;
    int stepsThisFrame;
    double effectTime,captionTime;
    float noticeUntil;
    Report report;
    Action afterSave;
    readonly Color gold=new Color(1,.86f,.56f),jade=new Color(.055f,.225f,.21f,.975f),red=new Color(.58f,.16f,.095f),paper=new Color(.95f,.895f,.755f),dark=ModeSkin.Hex(0x49311f);
    readonly Dictionary<int,int> focused=new Dictionary<int,int>();
    int navigationIndex,navigationCount,navigationPage=-1;
    bool keyboard,activate;
    float buttonTime;
    float Scale=>Mathf.Max(.01f,Mathf.Min(Screen.safeArea.width/1440,Screen.safeArea.height/810));
    Vector2 Logical(Vector2 pixel)=>new Vector2(720+(pixel.x-Screen.safeArea.center.x)/Scale,405+(Screen.safeArea.center.y-pixel.y)/Scale);
    string L(string zh,string en)=>ModePort.Locale==FTProject.Language.English?en:Zh(zh);
    string Zh(string value)=>ModePort.Locale==FTProject.Language.ChineseTraditional?Words.Traditional(value):value;
    string Title(string key)
    {
        if(key==null)return "—";
        if(IsEnemyEntry(key))return UnitName(key[1]-'0');
        if(Catalog.Kinds.Contains(key))return L(book.Stats(key).name,Words.Tower(key));
        var c=book.Get(key);
        if(c!=null)return L(c.label,Words.Name(c.id));
        return key;
    }
    string Effect(string key)
    {
        if(IsEnemyEntry(key))return EnemyDescription(key[1]-'0');
        var c=book.Get(key);
        if(c==null)return Catalog.Kinds.Contains(key)?TowerText(key):"";
        return L(c.effect,Words.Effect(key));
    }
    string TowerText(string key)
    {
        var t=book.Stats(key);
        return L(t.rule,Words.Role(key))+"\n"+L("建造金 ","Gold ")+t.cost+"    "+L("伤害 ","DMG ")+t.damage+" / "+t.intervalSeconds+"s    "+L("射程 ","Range ")+t.radiusCells;
    }
    void Awake()
    {
        skin=new ModeSkin(art,font,bodyFont);
        cam=Camera.main;
        try
        {
            if(!table||!manifest||!towerInfo||!bulletData)throw new Exception("E-DATA");
            var hash=Newtonsoft.Json.Linq.JObject.Parse(manifest.text)["sha256"].ToString();
            if(ExpeditionStore.Hash(table.text)!=hash)throw new Exception("E-HASH");
            book=Catalog.Load(table.text,towerInfo.text,bulletData.text);
            foreach(var entry in book.cards)
                if(!Words.HasEntry(entry.id))throw new Exception("E-TEXT "+entry.display);
            controls=ModePort.CreateBattleControls?.Invoke()??throw new Exception("E-CONTROLS");
            BindHud();
            PrepareCourt();
            main=store=new ExpeditionStore(ModePort.Folder,book);
            CleanSavedView();
            effects=PlayerPrefs.GetInt(ModePort.Key+"fx",1)!=0;
            // 首页设置独立打开，远征内的设置才叠在当前页面上。
            if(ModePort.Settings)Root(36);
            if(store.Warning!=null)Push(28);
        }
        catch(Exception e){fatal=e.Message;}
        ModePort.Settings=false;
    }
    void Home()=>ModePort.Visit?.Invoke("ModeHub",null);
    void Lobby()
    {
        battleClock.Reset();zoom=1;center=Vector3.zero;restoreCamera=false;
        store=main;practiceMap=null;Root(2);
    }
    void Toast(string msg){notice=msg;noticeUntil=Time.unscaledTime+BattleHud.NoticeSeconds;}
    void Root(int id)
    {
        // 出售、选词条和回退波次都可能重建同一战场的页面栈。
        if(id!=6||stack[0]!=6)quickPause=false;
        stack.Clear();stack.Add(id);Cancel();notice=null;
    }
    void Push(int id){if(id==51||id==31||id==45)reading=Vector2.zero;stack.Add(id);ReleasePointer();}
    void Pop(){if(stack.Count>1)stack.RemoveAt(stack.Count-1);ReleasePointer();}
    void Pause()
    {
        timedChoice=null;battleClock.ClearPendingSteps();Push(24);
    }
    void Back()
    {
        if(fatal!=null){Home();return;}
        if(store.Locked)
        {
            if(page==49){Pop();return;}
            if(page==28){if(run!=null)Pop();else Push(49);}else Push(28);
            return;
        }
        if(page==28){store.Warning=null;Pop();return;}
        if(stack.Count>1){Pop();return;}
        switch(page)
        {
            case 2:
            case 36:Home();break;
            case 3:if(practiceMap!=null)Root(35);else {SaveDraft();Lobby();}break;
            case 4:Root(3);Focus(talent);break;
            case 5:if(run.chapter==1)Root(4);else Pause();break;
            case 6:if(run.phase=="reveal"||!Cancel())Pause();break;
            case 29:case 30:Push(58);break;
            case 22:Pause();break;
            case 35:if(practiceHistory)Root(34);else Lobby();break;
            default:Lobby();break;
        }
    }
    void Bind(bool restoring=false)
    {
        if(run==null)
        {
            battleClock.Reset();
            report=game.Result;Root(report?.result=="win"?29:30);return;
        }
        if(run.phase=="route")
        {
            choices.Clear();choices.AddRange(run.loadout);difficulty=run.difficulty;talent=5+Max(0,Array.IndexOf(Catalog.Talents,run.talent));
            chosenRoute=0;Root(5);return;
        }
        if(run.phase=="chapter"){Root(22);return;}
        if(!restoring && Field && terrain==game.map)
        {
            // Wave choices temporarily own the field. Never carry a pending release across them.
            stack.Clear();stack.Add(6);
            ReleasePointer();hover=invalid=-1;
            if(selected>0 && game.Find(selected)?.cell!=cell ||
                selected==0 && cell>=0 && game.Preview(cell)==null ||
                placing!=null && (!run.loadout.Contains(placing)||game.Price(placing)>run.gold))Cancel();
        }
        else Root(6);
        if(game.Fighting&&restoring)Pause();
    }
    static bool Bad(string id)=>id!=null&&(id.StartsWith("TN")||id.StartsWith("MP"));
    void Send(string name,Action<Game> act,Action then=null)
    {
        try
        {
            if(store.Apply(store.Token,name,act))
            {
                if(name=="draft"&&store==main)PlayerPrefs.DeleteKey(ModePort.Key+"draft");
                then?.Invoke();return;
            }
            if(store.Locked){afterSave=then;Push(28);}
        }
        catch(Exception e)
        {
            if(name=="build"||name=="upgrade"||name=="sell")
                controls.Audio.Play(FTProject.SoundCue.UiInvalid);
            Toast(ErrorText(e.Message));
        }
    }
    void Flow(string name,Action<Game> act)
    {
        Send(name,act,()=>
        {
            if(name=="draft"||name=="replay")battleClock.Reset();
            if(name=="start")
            {
                battleClock.ClearPendingSteps();
                controls.Audio.Play(FTProject.SoundCue.RoundStart);
            }
            Bind();
        });
    }
    void Suspend()
    {
        timedChoice=null;
        ReleasePointer();placing=null;hover=-1;if(selected==0)cell=-1;
        if(game==null||fatal!=null||store.Locked)return;
        if(OnBattlePage&&game.Fighting)Pause();
        SaveDraft();store.Save(Capture());if(store.Locked)Push(28);
    }
    void OnApplicationFocus(bool value){background=!value;if(!value)Suspend();}
    void OnApplicationPause(bool pause){background=pause;if(pause)Suspend();}
    void OnApplicationQuit(){if(store!=null&&!store.Locked&&fatal==null){SaveDraft();store.Save(Capture());}}
    bool UpdateWaveChoice()
    {
        // 波间选择按真实时间倒数，暂停、后台和读档后的首帧不补算间隔。
        var draft=!quickPause&&Field&&page==6&&run.phase=="reveal"?run.draft:null;
        double elapsed=draft==timedChoice?Time.unscaledDeltaTime:0;
        timedChoice=draft;
        if(draft==null||!game.AdvanceWaveChoice(elapsed))return false;

        // 到期帧不让点击或回车穿透到布阵界面。
        consumed=true;activate=keyboard=false;
        buttonTime=Time.unscaledTime+.12f;
        Send("waveChoice",g=>g.SelectExpiredWaveEffect(),()=>
        {
            Bind();
            Toast(string.Format(L("选择超时，已随机选中「{0}」","Time's up. {0} was picked at random."),Title(game.TowerModifier)));
        });
        return true;
    }
    void Update()
    {
        stepsThisFrame=0;
        if(!background && Field)captionTime+=Time.unscaledDeltaTime;
        if(ModePort.Busy||background||controls!=null&&controls.Confirming){timedChoice=null;return;}
        UpdateContact();
        if(controls!=null&&controls.Contact.down&&contactValid){consumed=false;keyboard=false;activate=false;}
        if(page!=3&&(page!=6||run?.phase=="reveal")&&navigationPage==page&&navigationCount>0)
        {
            if(Input.GetKeyDown(KeyCode.Tab))
            {
                bool reverse=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
                int idx=focused.TryGetValue(page,out int saved)?saved:0;
                focused[page]=keyboard?(idx+(reverse?-1:1)+navigationCount)%navigationCount:idx%navigationCount;
                keyboard=true;
            }
            activate=keyboard&&Input.GetKeyDown(KeyCode.Return)&&Input.compositionString.Length==0&&!TouchScreenKeyboard.visible;
        }
        else activate=false;
        try
        {
            if(fatal==null&&!store.Locked&&UpdateWaveChoice())return;
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetMouseButtonDown(1))
            {if(Input.compositionString.Length==0&&(TouchScreenKeyboard.visible==false))Back();return;}
            if(fatal!=null)return;
            if(store.Locked){if(page!=28&&page!=49&&Input.GetMouseButtonDown(0))Push(28);return;}
            if(FinishingCourt)effectTime+=Time.unscaledDeltaTime;
            if(page==3)ScrollInput();
            if(page==6)Pointer();
            if(Field&&OnBattlePage)
            {
                // 指针和可读提示在暂停时仍工作，怪物、子弹和冷却只消耗战斗步数。
                float realDelta=Time.unscaledDeltaTime;
                if(TimeHeld||resumedFrame==Time.frameCount)return;
                if(!game.Fighting)
                {
                    effectTime+=realDelta;
                    return;
                }
                int steps=battleClock.ConsumeFrame(realDelta);
                for(int i=0;i<steps;i++)
                {
                    int hp=run.life;
                    store.Step();
                    ++stepsThisFrame;
                    effectTime+=FTProject.BattleClock.StepSeconds;
                    if(store.Locked)
                    {
                        battleClock.ClearPendingSteps();
                        afterSave=()=>Bind(true);Push(28);break;
                    }
                    ReadCombatEvents();
                    if(run!=null?run.life<hp:game.Result?.result=="loss")controls.Audio.Play(FTProject.SoundCue.EnemyLeak);
                    if(!game.Fighting)
                    {
                        if(run!=null)controls.Audio.Play(FTProject.SoundCue.RoundClear);
                        battleClock.ClearPendingSteps();
                        Bind();
                        break;
                    }
                }
            }
        }
        catch(Exception e){fatal=e.Message;}
    }
    void LateUpdate()
    {
        if(fatal==null)try{RenderPortrait();RenderCourt();}catch(Exception e){fatal="E-VIEW "+e.Message;Debug.LogException(e);}
        if(fatal!=null)controls?.Close();
    }
    void Fill(Rect rect,Color color)
    {
        GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Label(Rect rect,string value,int size,Color color)=>skin.Text(rect,value,size,color);
    void Panel(float x,float y,float w,float h,string text="",int size=26,bool light=false)
    {
        var r=new Rect(x,y,w,h);
        skin.Card(r,light);
        Label(new Rect(x+15,y+6,w-30,h-12),text,size,light?dark:gold);
    }
    bool behindDialog;
    bool Hit(Rect r,bool enabled=true)
    {
        if(controls!=null&&controls.Confirming || behindDialog || !enabled || ModePort.Busy ||
            store!=null&&store.Locked&&page!=28&&page!=49)return false;
        if(Event.current.isMouse && (!contactValid || Event.current.button!=0))
        {
            if(!contactValid)GUIUtility.hotControl=0;
            return false;
        }
        if(page==6 && Event.current.isMouse && controls.OverUI(controls.Contact.position))return false;
        if(page==6&&consumed&&Event.current.isMouse)return false;
        int order=navigationIndex++;
        bool focus=keyboard&&focused.TryGetValue(page,out var n)&&n==order;
        if(focus)
        {
            Fill(new Rect(r.x+8,r.yMax-6,r.width-16,4),mint);
            if(activate&&Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Return)
            {activate=false;Event.current.Use();keyboard=false;return true;}
        }
        if(!GUI.Button(r,"",GUIStyle.none)||Time.unscaledTime<buttonTime)return false;
        focused[page]=order;
        buttonTime=Time.unscaledTime+.12f;
        return true;
    }
    bool Btn(float x,float y,float w,float h,string text,bool enabled=true,bool hot=false,int size=24)
    {
        var box=new Rect(x,y,w,h);
        bool large=h>105||text.Contains("\n")&&h>76;
        if(large)skin.Card(box,!hot);
        else skin.Control(box,hot,enabled);
        var color=large&&!hot?dark:Color.white;
        if(!enabled)color=large&&!hot?new Color(.32f,.35f,.33f):new Color(.90f,.87f,.78f);
        float pad=Min(w*.12f,large?18:15);
        Label(new Rect(x+pad,y+5,w-pad*2,h-10),text,size,color);
        return Hit(box,enabled);
    }
    bool Confirm(string title,string body,bool ok=true)
    {
        if(Window(title,862,456))return false;
        Txt(361,290,718,194,body,24);
        if(LightButton(new Rect(352,511,351,70),L("取消","Cancel"))){Back();return false;}
        return Btn(736,511,351,70,L("确认","Confirm"),ok,true);
    }
    void OnGUI()
    {
        if(Event.current.type==EventType.Layout)return;
        int drawingPage=page;
        navigationIndex=0;
        var oldMatrix=GUI.matrix;
        int rootPage=stack[0];
        var bg=skin.Sheet(page==29||rootPage==36?5:rootPage==2?11:6);
        if(!bg)bg=skin.Sheet(6);
        if(!Field&&!FinishingCourt&&bg)GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),bg,ScaleMode.ScaleAndCrop);
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.safeArea.center.x-720*Scale,Screen.height-Screen.safeArea.center.y-405*Scale),Quaternion.identity,Vector3.one*Scale);
        if(fatal==null&&Event.current.type==EventType.Repaint&&rootPage==2&&page!=2)
        {
            behindDialog=true;
            try{LobbyScreen();}
            finally{behindDialog=false;}
        }
        // These pages are the actual classic uGUI prefabs. IMGUI is only
        // responsible for expedition-specific information, choices and navigation.
        if(fatal==null&&Field&&(page==7||page==8||page==24||controls.Confirming))
        {
            GUI.matrix=oldMatrix;
            return;
        }
        if(page!=2&&page!=3&&(!Field||page!=6&&page!=7))Fill(new Rect(-1200,-800,3840,2410),new Color(.012f,.062f,.065f,.55f));
        if(fatal!=null)
        {
            Panel(280,210,880,270,L("远征暂不可用，原件已保留","Expedition unavailable. Original data retained.")+"\n"+ErrorText(fatal));
            if(Btn(300,510,400,78,L("重试","Retry")))ModePort.Visit?.Invoke("Expedition",null);
            if(Btn(730,510,400,78,L("首页","Modes")))Home();
        }
        else if(OnBattlePage||page==42)BattleUI();
        else if(page==56)PauseDialog();
        else if(page==22)ChapterSummary();
        else if(page<=5)StartUI();
        else OtherUI();
        var back=new Rect(22,16,115,54);
        if(!Field||page!=6)
        {
            skin.Back(back,L("← 返回","← Back"));
            if(Hit(back))Back();
        }
        if(notice!=null&&noticeUntil>Time.unscaledTime && (!Field || page==6 && run.phase!="reveal"))
            Panel(300,608,840,54,notice,21);
        if(ModePort.Error!=null)Panel(300,100,840,70,ErrorText(ModePort.Error),20);
        if(ModePort.Busy)Fill(new Rect(-1000,-800,3500,2400),new Color(0,0,0,.5f));
        if(Event.current.type==EventType.Repaint&&page==drawingPage)
        {
            navigationPage=page;navigationCount=navigationIndex;
            if(keyboard&&navigationCount>0&&(!focused.TryGetValue(page,out int n)||n>=navigationCount))focused[page]=0;
        }
        GUI.matrix=oldMatrix;
    }
}
}
