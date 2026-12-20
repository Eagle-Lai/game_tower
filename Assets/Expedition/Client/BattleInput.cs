using System.Linq;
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
    int pressCell=-1;
    string placing;
    void ReleasePointer()
    {
        pressed=drag=scrolling=false;hover=invalid=-1;blocked=controls!=null&&controls.Contact.held;
    }
    bool Cancel()
    {
        bool active=selected>0||cell>=0||placing!=null||drag||invalid>=0;
        ReleasePointer();placing=null;cell=-1;selected=0;return active;
    }
    string BlockReason(int c)
    {
        if(game.TowerAt(c)!=null)return L("该位置已有防御塔","A tower already occupies this tile");
        if(c==terrain.Start)return L("怪物入口不能建塔","Cannot build on the entrance");
        if(c==terrain.End)return L("终点不能建塔","Cannot build on the exit");
        if(terrain.Tile(c)=='#')return L("这里有障碍物","An obstacle blocks this tile");
        if(terrain.Tile(c)!='.')return L("此格不可建造","Reserved tile");
        return L("须保留入口至出口的通路","Leave a path to the exit");
    }
    void Invalid(int c)
    {
        invalid=placing==null?c:-1;flashUntil=Time.unscaledTime+BattleHud.FlashSeconds;
        controls.Audio.Play(FTProject.SoundCue.TowerBuildFail);
        Toast(BlockReason(c));
    }
    void Place(int c,string kind,bool dragging)
    {
        if(!EditingField || c<0 || !run.loadout.Contains(kind))return;
        if(game.Preview(c)==null){if(dragging)Cancel();Invalid(c);return;}
        int missing=game.Price(kind)-run.gold;
        if(missing>0)
        {
            if(dragging)Cancel();
            controls.Audio.Play(FTProject.SoundCue.TowerBuildFail);
            Toast(L("金币不足，还差 ","Gold needed: ")+missing);
            return;
        }
        Send("build",g=>g.Build(c,kind),()=>
        {
            arrivals.Add(game.TowerAt(c));
            Cancel();
            notice=null;
            controls.Audio.Play(FTProject.SoundCue.TowerBuild);
        });
    }
    bool OverHud(Vector2 raw)
    {
        var pt=Logical(raw);
        return controls.OverUI(raw) || (run.wave==10 && new Rect(365,105,663,61).Contains(pt)) ||
            (run.wave==5||run.wave==8&&run.risk) && new Rect(380,110,628,48).Contains(pt);
    }
    void Pointer()
    {
        if(invalid>=0 && Time.unscaledTime>=flashUntil)invalid=-1;
        if(terrain!=game.map||run.phase=="reveal")return;
        var input=controls.Contact;
        bool ui=OverHud(input.position) || input.count>1 && OverHud(Input.GetTouch(1).position);
        if(controls.Navigate(ref center,ref zoom,ui,placing!=null||cell>=0,drag))
        {
            pressed=false;hover=-1;consumed=true;return;
        }
        if(drag && !input.held && !input.up){Cancel();return;}
        if(!input.valid){hover=-1;return;}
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
            if(ui){pressed=false;return;}
            if(cell>=0){Cancel();consumed=true;return;}
            invalid=-1;pressCell=hover;press=raw;pressed=true;drag=false;
        }
        if(pressed&&!drag&&(ui||hover!=pressCell||!BattleContact.IsTap(raw,press)))pressed=false;
        if(!pressed||!input.up)return;
        pressed=false;
        if(drag)
        {
            drag=false;
            if(hover<0)Cancel();else Place(hover,placing,true);
            return;
        }
        if(hover<0)return;
        int hit=hover;
        var tower=game.TowerAt(hit);
        if(tower!=null)
        {
            if(placing!=null)Toast(BlockReason(hit));
            placing=null;selected=tower.id;cell=hit;ranges=true;
            controls.Audio.Play(FTProject.SoundCue.TowerSelect);
            return;
        }
        if(!game.Editable)return;
        if(placing!=null){Place(hit,placing,false);return;}
        if(Candidate(hit)==null){Invalid(hit);return;}
        controls.Audio.Play(FTProject.SoundCue.UiClick);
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
    void StartWave()
    {
        if(run.towers.All(t=>t.Mode==FTProject.AttackMode.Glue))Push(42);
        else Flow("start",g=>g.Begin());
    }
    void BattleUI()
    {
        if(page==42){if(Confirm(L("没有输出塔","No damage towers"),L("仍要开波吗？","Start anyway?")))Flow("start",g=>g.Begin());return;}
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
    }
}
}
