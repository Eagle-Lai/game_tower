using static System.Math;
using UnityEngine;
using FTProject.AOT;
namespace Songfeng
{
public sealed partial class ExpeditionView : MonoBehaviour
{
    string ModifierSign(string id)=>id[1]=='P'?L("↑ 增益","↑ Buff"):L("↓ 减益","↓ Debuff");
    void ChoiceCountdown(Rect box)
    {
        int seconds=(int)Ceiling(run.draft.remainingSeconds);
        bool urgent=seconds<=5;
        skin.Box(box,0xffdc83,urgent?0x9b422b:0x165443,urgent?0x582010:0x083b35,16,2);
        string label=string.Format(L("{0} 秒后随机选择","Random pick in {0}s"),seconds);
        Label(box,label,20,Color.white);
    }
    void WaveChoicePanel()
    {
        var draft=run.draft;
        string enemy=draft.enemy;
        skin.Card(new Rect(119,138,1202,607));
        Left(158,151,414,53,L("守住本波","Wave cleared")+"  ·  "+(run.wave-1)+" / 10",28,0xffdf9e,true);
        Txt(573,151,705,53,L("第 ","Wave ")+draft.wave+L(" 波开战时生效，仅持续该波"," only · Effects start when combat begins"),23,0xffedc6,TextAnchor.MiddleRight,true);

        skin.Plate(new Rect(150,215,1140,128));
        skin.Badge(new Rect(174,236,87,87),20);
        Left(282,230,156,39,L("敌方效果","Enemy effect"),24,0x482b13,true);
        Tag(new Rect(442,232,131,35),ModifierSign(enemy),Bad(enemy));
        Left(282,271,292,51,Title(enemy),28,0x482b13,true);
        Fill(new Rect(592,237,2,84),Ink(0xd7b886));
        Left(618,226,643,106,WaveDescription(enemy),24,0x482b13,true);

        Txt(465,348,510,63,L("防御塔效果 · 选择一项","Choose one tower effect"),28,0xffe6ab,TextAnchor.MiddleCenter,true);
        ChoiceCountdown(new Rect(985,356,302,47));
        for(int i=0;i<draft.towers.Length;i++)
        {
            string id=draft.towers[i];
            float x=150+386*i;
            var card=new Rect(x,415,368,299);
            skin.Plate(card);
            skin.Badge(new Rect(x+19,433,62,62),21);
            Left(x+88,436,142,56,Title(id),26,0x482b13,true);
            Tag(new Rect(x+236,445,113,37),ModifierSign(id),Bad(id));
            Fill(new Rect(x+26,506,316,2),Ink(0xd9bd8f));
            Txt(x+23,512,322,111,Effect(id),23,0x492913,TextAnchor.MiddleCenter,true);
            var pick=new Rect(x+35,634,298,57);
            skin.Control(pick,false);
            Label(pick,L("选择","Choose"),23,Color.white);
            if(page==6&&Hit(card))
            {
                Flow("waveChoice",g=>g.SelectWaveEffect(id));
                return;
            }
        }
    }
    void Threat()
    {
        if(run.phase=="reveal")return;
        if(run.wave!=10)
        {
            if(run.wave==5||run.wave==8&&run.risk)
            {
                var banner=new Rect(380,110,628,48);
                skin.Card(banner);
                Label(banner,L("精英  ·  ","Elite  ·  ")+Affix(game.Elite(run.wave)),21,gold);
            }
            return;
        }
        var r=new Rect(365,105,663,61);
        int role=5+run.chapter;
        var boss=run.mobs.Find(m=>m.type==role);
        skin.Card(r);
        Portrait(new Rect(366,104,57,57),book.units[role].model);
        var title=UnitName(role)+(book.units[role].air?L(" · 飞行"," · Air"):L(" · 地面"," · Ground"));
        if(boss==null)
        {
            var spawn=run.pending.Find(s=>s.type==role);
            string tail=run.king?L("击败首领，清理剩余敌群","Boss defeated. Clear remaining enemies."):
                game.Fighting&&spawn!=null?L("入场倒计时 ","Arrives in ")+Max(0,spawn.at-game.Now).ToString("F1")+"s":
                L("护卫 ","Guards ")+(game.Row.total-1)+L("  ·  逃脱立即失败","  ·  Escape ends the run");
            Label(new Rect(423,107,595,55),title+"     "+tail,22,gold);
        }
        else
        {
            bool alert=boss.Has("warn",game.Now);
            Label(new Rect(425,106,596,32),title+"    "+Ceiling(boss.hp)+"/"+boss.max+
                L("    盾 ","    Shield ")+Ceiling(boss.shield)+"    "+
                (alert?L("空中援军将至","Fliers incoming"):L("阶段 ","Phase ")+(boss.phase+1)),21,alert?fire:gold);
            Fill(new Rect(391,137,610,10),dark);
            Fill(new Rect(391,137,610*(float)(boss.hp/boss.max),10),fire);
            Fill(new Rect(391,148,610*(float)(boss.shield/boss.max),5),ice);
            foreach(var pct in book.units[role].thresholds)Fill(new Rect(391+610*(float)pct,134,3,16),paper);
        }
    }
    Vector2 reading;
    float readingLimit;
    void OpenReading(int pageId){reading=Vector2.zero;Push(pageId);}
    void ReadText(Rect viewport,string value)
    {
        var s=new GUIStyle(skin.Style(24)){alignment=TextAnchor.UpperLeft};
        float w=viewport.width-30;
        float h=Max(viewport.height,s.CalcHeight(new GUIContent(value),w)+16);
        readingLimit=Max(0,h-viewport.height);
        if(Input.touchCount==1&&viewport.Contains(Logical(Input.GetTouch(0).position))&&Event.current.type==EventType.Repaint)
            reading.y=Mathf.Clamp(reading.y+Input.GetTouch(0).deltaPosition.y/Scale,0,readingLimit);
        if(readingLimit>0)
        {
            float thumb=Max(22,viewport.height*viewport.height/h);
            Fill(new Rect(viewport.xMax-21,viewport.y+(viewport.height-thumb)*Mathf.Clamp01(reading.y/readingLimit),4,thumb),red);
        }
        reading=GUI.BeginScrollView(viewport,reading,new Rect(0,0,w,h));
        ModeSkin.SetTextColor(s,dark);
        GUI.Label(new Rect(0,0,w,h),value,s);
        GUI.EndScrollView();
    }
}
}
