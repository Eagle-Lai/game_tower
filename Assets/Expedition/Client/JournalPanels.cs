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
    static bool IsEnemyEntry(string id)=>id!=null&&id.Length==2&&id[0]=='U'&&id[1]>='0'&&id[1]<='8';
    string EnemyDescription(int i)
    {
        var u=book.units[i];
        var kind=u.air?L("飞行","Air"):L("地面","Ground");
        var body=kind+"    "+L("基础生命 ","Base HP ")+u.baseHP+"\n"+
            L("移速 ","Speed ")+u.speed+L(" 格/秒    护甲 "," cells/s    Armour ")+u.armor+"\n"+
            L("击杀金 ","Kill gold ")+u.gold+"    "+(i>=6?L("逃脱立即失败","Escape ends the run"):L("漏怪伤害 ","Leak damage ")+u.leak);
        if(i>=6)body+="\n\n"+L(u.phases,Words.Boss(i));
        else if(i==5)body+="\n\n"+L("词缀在选路时确定。第五波出现，险路第八波追加一名。","Affixes are set on the route screen. One spawns on wave 5 and another on wave 8 on risky routes.");
        else if(i==4)body+="\n\n"+L("沿飞行线直达出口，不受地面改道影响。","Follows the flight line directly to the exit, ignoring ground detours.");
        return body;
    }
    string Discovery(string id)=>profile.owned.Contains(id)?L("已取得","Owned"):profile.seen.Contains(id)?L("曾见过","Seen"):L("尚未遇见","Unseen");
    string CategoryText(string id)
    {
        if(IsEnemyEntry(id))return book.units[id[1]-'0'].air?L("飞行","Air"):L("地面","Ground");
        var c=book.Get(id);
        if(c==null)return L("防御塔","Tower");
        switch(c.family)
        {
            case "waveModifiers":return (id[0]=='T'?L("塔方","Towers"):L("怪物方","Enemies"))+(id[1]=='P'?L(" ↑ 增益"," ↑ Buff"):L(" ↓ 减益"," ↓ Debuff"))+L(" · 一波"," · One wave");
            case "eliteAffixes":return L("精英专属","Elite only");
            case "talents":return L("开局天赋","Talent");
            default:return "";
        }
    }
    void CodexDetail()
    {
        skin.Page(Title(detail),detail,Discovery(detail));
        if(Catalog.Kinds.Contains(detail))
        {
            Txt(169,174,1102,52,L(book.Stats(detail).rule,Words.Role(detail)),22);
            for(int grade=1;grade<=FTProject.TowerRoster.MaxGrade;grade++)
            {
                int x=150+386*(grade-1);
                var t=book.Stats(detail,grade);
                skin.Plate(new Rect(x,239,367,443));
                Label(new Rect(x+16,249,335,51),L("等级 ","Level ")+grade,31,dark);
                Portrait(new Rect(x+86,304,195,191),t.model,true);
                var text=(grade==1?L("建造 ","Build "):L("升级 ","Upgrade "))+t.cost+"    "+
                    L("伤害 ","Damage ")+t.damage+"\n"+L("射程 ","Range ")+t.radiusCells+L("    间隔 ","    Interval ")+t.intervalSeconds+"s";
                if(detail=="MO")text+="\n"+L("盲区 ","Blind radius ")+t.inner+L("    爆炸半径 ","    Blast ")+t.special+"\n"+L("延迟 ","Delay ")+t.delay+"s";
                else if(detail=="MI")text+="\n"+L("追踪速度 ","Tracking speed ")+t.special;
                else if(detail=="FL")text+="\n"+L("扇角 ","Cone ")+t.special+"°";
                else if(detail=="GL")text+="\n"+L("减速 ","Slow ")+t.special+"%";
                Label(new Rect(x+15,497,337,168),text,24,dark);
            }
            return;
        }
        skin.Plate(new Rect(155,191,1129,476));
        var rect=new Rect(188,299,249,249);
        if(IsEnemyEntry(detail))Portrait(rect,book.units[detail[1]-'0'].model,true);else IconFor(rect,detail);
        string content=CategoryText(detail)+"\n\n"+Effect(detail);
        var card=book.Get(detail);
        if(card!=null)
        {
            if(card.family=="talents"&&card.unlockEssence>0)
                content+="\n\n"+(profile.unlocked.Contains(detail)?L("已解锁","Unlocked"):L("研习解锁所需精华 ","Essence to unlock ")+card.unlockEssence);
        }
        ReadText(new Rect(468,228,794,410),content);
    }
    void Results()
    {
        bool won=report.result=="win";
        string title=report.practice?L("练习结算","Practice"):won?L("远征胜利","Victory"):report.result=="loss"?L("远征失利","Defeat"):L("结束远征","Run ended");
        skin.Page(title,"",L("局种子 ","Seed ")+report.seed);
        var last=report.waves.LastOrDefault();
        string cause=report.result=="loss"?(report.bossEscaped?L("首领逃脱，防线失守","The boss escaped."):L("漏怪耗尽了生命","Leaks depleted all life.")):
            report.result=="win"?L("最后一波已守住","Final wave cleared"):L("按已完成进度结算精华","Essence for completed progress");
        var map=book.Find(last?.map);
        skin.FullImage(won?8:7,new Rect(193,207,467,290),ScaleMode.ScaleToFit);
        Txt(171,506,498,61,won&&!report.practice?L("三章尽守","All chapters clear"):Source(report.result),34,won?0x006254:0x932416,TextAnchor.MiddleCenter,true);
        Txt(166,569,508,61,cause,22);
        Left(733,183,555,55,(map==null?"—":StageName(map))+"  ·  "+DifficultyText(report.difficulty),25,0x472a13,true);
        StatRow(732,244,553,L("完成波次","Cleared"),report.cleared+(report.practice?"/10":"/30"));
        StatRow(732,302,553,L("剩余生命","HP"),(last?.life??0).ToString());
        StatRow(732,360,553,L("开局天赋","Talent"),book.Get(report.talent)==null?"—":Title(report.talent));
        StatRow(732,418,553,L("精英 / 章节","Elites / chapters"),report.elites+"  /  "+report.chapters);
        skin.Plate(new Rect(732,493,555,124));
        skin.Badge(new Rect(748,519,72,72),0);
        Txt(1119,521,151,71,"+"+report.earned,36,0x983416,TextAnchor.MiddleCenter,true);
        string breakdown=report.practice?L("练习不影响远征和永久进度","Practice leaves your expedition and permanent progress unchanged."):
            report.regularEssence+report.firstEssence!=report.earned?L("本局精华总计","Total essence earned"):
            L("波次、精英与通关  +","Waves, elites and clears  +")+report.regularEssence+"\n"+
            L("地图首通  +","First map clears  +")+report.firstEssence;
        Left(827,503,285,105,breakdown,18);
        Left(154,649,511,64,report.practice?L("练习不会覆盖正式远征。","Expedition progress is safe."):L("研习精华已结算。","Research essence awarded."),19);
        if(LightButton(new Rect(690,652,173,63),L("远征大厅","Lobby"))){Lobby();return;}
        if(Btn(877,652,157,63,L("逐波复盘","Review"),report.waves.Count>0)){reviewIndex=notesIndex=0;Push(31);}
        if(Btn(1048,652,240,63,L("再来一局","New run"),true,true)){Lobby();RequestNew();}
    }
}
}
