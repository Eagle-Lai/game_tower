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
    IBattleControls controls;
    bool contactValid=true;
    void UpdateContact()
    {
        contactValid=controls==null||controls.Contact.valid;
        if(!contactValid)
        {
            if(pressed||drag||placing!=null)Cancel();
            consumed=true;blocked=true;
        }
    }
    int selected,cell=-1,hover=-1,invalid=-1;
    float flashUntil;
    bool pressed,drag,blocked,consumed;
    Vector2 press;
    string placing;
    void ReleasePointer()
    {
        pressed=drag=scrolling=false;blocked=controls!=null&&controls.Contact.held;
    }
    bool Cancel()
    {
        bool active=selected>0||cell>=0||placing!=null||drag;
        ReleasePointer();placing=null;cell=hover=-1;selected=0;return active;
    }
    void Invalid(int c)
    {
        invalid=c;flashUntil=Time.unscaledTime+2;
        Toast(terrain.Tile(c)!='.'||game.TowerAt(c)!=null?L("此格不可建造","Occupied or reserved"):L("须保留入口至出口的通路","Leave a path to the exit"));
    }
    void Place(int c,string kind,bool dragging)
    {
        if(game.Preview(c)==null){Invalid(c);if(dragging)Cancel();return;}
        Send("build",g=>g.Build(c,kind),()=>{arrivals.Add(game.TowerAt(c));Cancel();controls.Audio.Play(FTProject.SoundCue.TowerBuild);});
    }
    bool OverHud(Vector2 raw)
    {
        var pt=Logical(raw);
        bool warning=run.wave==10||run.wave==5||run.wave==8&&run.risk;
        return controls.OverUI(raw)||warning&&new Rect(363,101,668,67).Contains(pt)||
            noticeUntil>Time.unscaledTime&&new Rect(300,608,840,75).Contains(pt);
    }
    void Pointer()
    {
        if(terrain!=game.map||run.phase=="reveal")return;
        var input=controls.Contact;
        bool ui=OverHud(input.position);
        if(controls.Navigate(ref center,ref zoom,ui,placing!=null||cell>=0,drag))
        {
            pressed=false;consumed=true;return;
        }
        if(!input.valid)return;
        if(blocked){if(!input.held)blocked=false;return;}
        SinglePointer(input,ui);
    }
    void SinglePointer(BattleContact input,bool ui)
    {
        if(page!=6||blocked||!contactValid||terrain!=game.map||run.phase=="reveal")return;
        var raw=input.position;
        hover=ui?-1:Pick(raw);
        if(input.down)
        {
            consumed=false;
            if(ui)return;
            if(cell>=0){Cancel();consumed=true;return;}
            press=raw;pressed=true;drag=false;
        }
        if(!pressed||!input.up)return;
        pressed=false;
        if(drag)
        {
            drag=false;
            if(hover<0)Cancel();else Place(hover,placing,true);
            return;
        }
        if(hover<0||!BattleContact.IsTap(raw,press)||Pick(press)<0)return;
        int hit=hover;
        var tower=game.TowerAt(hit);
        if(tower!=null){placing=null;selected=tower.id;cell=hit;ranges=true;return;}
        if(!game.Editable)return;
        if(placing!=null){Place(hit,placing,false);return;}
        if(game.Preview(hit)==null){Invalid(hit);return;}
        cell=hit;
    }
    string Wallet()=>L("生命 ","HP ")+run.life+"/"+run.maxLife+L("   建造金 ","   Gold ")+run.gold;
    string WaveDescription(string id)
    {
        string text=Effect(id);
        if(run.wave==10&&" MP01 MP08 MP09 MP12 MP15 MN01 MN06 MN07 MN08 MN11 MN14 ".Contains(" "+id+" "))
            text+="\n"+L("首领移速项 ","Boss speed term ")+(book.Get(id).values[0]*.5).ToString("+0.##;-0.##;0")+"%";
        return text;
    }
    string CompactStatus(string id,bool tower)
    {
        string side=tower?L("塔 ","Tower "):L("怪 ","Enemy ");
        if(id==null)return side+(run.phase=="reveal"&&tower?L("待选择","Choose one"):L("无临时状态","No modifier"));
        return side+(id[1]=='P'?"↑ ":"↓ ")+Title(id);
    }
    string Status(string id,bool tower)=>CompactStatus(id,tower)+(id==null?"":"   "+WaveDescription(id));
    void StartWave()
    {
        if(run.towers.All(t=>t.Mode==FTProject.AttackMode.Glue))Push(42);
        else Flow("start",g=>g.Begin());
    }
    void BattleUI()
    {
        if(page==42){if(Confirm(L("没有输出塔","No damage towers"),L("仍要开波吗？","Start anyway?")))Flow("start",g=>g.Begin());return;}
        if(page==11){Forecast();return;}
        if(page==55){WavePanel();return;}
        CombatLabels();
        if(run.phase=="reveal")
        {
            // 留出经典 HUD 的上、下操作区，避免选卡与底栏按钮同时响应一次点击。
            var previousMatrix=GUI.matrix;
            GUI.matrix=previousMatrix*Matrix4x4.TRS(new Vector3(72,0,0),Quaternion.identity,new Vector3(.9f,.9f,1));
            try { WaveChoicePanel(); }
            finally { GUI.matrix=previousMatrix; }
            return;
        }
        Threat();
        if(placing!=null||cell>=0&&selected==0)
        {
            var path=game.Preview(placing==null?cell:hover);
            if(path!=null)Panel(525,612,390,50,L("地面路线 ","Path ")+(path.Count-1)+"  Δ "+(path.Count-run.path.Count),21);
        }
    }
    int AirCount=>game.Row.counts[4]+(run.chapter==2?game.Row.counts[6]:0);
    string Counts()
    {
        var row=game.Row;
        int airCount=AirCount;
        return L("地面 ","Ground ")+(row.total-airCount+(run.wave==8&&run.risk?1:0))+L("  飞行 ","   Air ")+airCount;
    }
    void Forecast()
    {
        if(Window(L("来袭情报","Wave intel"),909,611))return;
        Left(330,196,562,48,StageName(game.map)+"    "+L("第 ","Wave ")+run.wave+L(" 波",""),26,0x502d13,true);
        Tag(new Rect(865,198,243,42),Counts());
        var roles=Enumerable.Range(0,7).Where(i=>game.Row.counts[i]>0||i==5&&run.wave==8&&run.risk).ToArray();
        float tile=772f/Max(1,roles.Length);
        for(int j=0;j<roles.Length;j++)
        {
            int i=roles[j],k=i==6?5+run.chapter:i,count=game.Row.counts[i]+(i==5&&run.wave==8&&run.risk?1:0);
            float x=334+j*tile;
            Portrait(new Rect(x+tile*.5f-45,243,90,90),book.units[k].model,true);
            Txt(x,331,tile,41,UnitName(k)+" ×"+count,19,0x492812,TextAnchor.MiddleCenter,true);
        }
        string text=Counts()+"    "+run.wave+"/10   "+ModifierTiming()+"\n"+
            Status(game.TowerModifier,true)+"\n"+Status(game.EnemyModifier,false)+"\n";
        for(int i=0;i<7;i++)
        {
            int n=game.Row.counts[i]+(i==5&&run.wave==8&&run.risk?1:0);
            if(n==0)continue;
            int k=i==6?5+run.chapter:i;
            text+="\n"+UnitName(k)+" ×"+n+(game.Fighting||run.wave==1?L("    生命 ","    HP "):L("    波间效果前生命 ","    HP before modifiers "))+game.Health(k,false,k==5&&run.wave==8?.8:1)+"    "+L("基础移速 ","Base speed ")+book.units[k].speed;
            if(i==5)foreach(string id in game.Elite(run.wave))text+="\n"+Title(id)+"   "+Effect(id);
            if(i==6)text+="\n"+L(book.units[k].phases,Words.Boss(k));
        }
        skin.Plate(new Rect(330,380,780,139));
        ReadText(new Rect(348,396,750,107),L(game.map.hint,MapHint(game.map))+"\n"+text);
        StatusTags(531);
        if(Chip(new Rect(332,601,128,56),L("地面线","Ground"),ground))ground=!ground;
        if(Chip(new Rect(469,601,128,56),L("飞行线","Air"),air))air=!air;
        if(run.phase=="reveal")ChoiceCountdown(new Rect(605,605,230,48));
        if(Btn(843,601,265,56,run.phase=="reveal"?L("返回选择","Return to pick"):L("返回棋盘","Back to field"),true,true)){Pop();if(page==55)Pop();}
    }
}
}
