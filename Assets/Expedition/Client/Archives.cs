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
    int notesIndex;
    string Summary()=>run==null?"—":L("章节 ","Chapter ")+run.chapter+"  "+run.map+"  "+run.wave+"/10  ·  "+Source(run.phase)+"\n"+Wallet()+"\n"+store.SavedAt;
    void OtherUI()
    {
        switch(page)
        {
            case 24:
                PauseDialog();break;
            case 26:
                ResumeDialog();
                break;
            case 27:
                bool replace=stack[0]==2;
                if(Confirm(replace?L("结清旧局并重新开始？","Settle the old run and restart?"):L("放弃远征？","Abandon this run?"),
                    L("按已完成进度结算精华。经典进度不受影响。\n已守住 ","Earn essence for completed progress. Classic is unaffected.\nCleared ")+run.report.cleared+L(" 波，精英 "," waves, elites ")+run.report.elites))
                    Send("abandon",g=>g.Finish("abandon"),()=>{if(replace)NewDraft();else Bind();});
                break;
            case 58:
                if(Confirm(L("返回远征大厅？","Return to the lobby?"),L("本局已结算。","The run has ended.")))Lobby();
                break;
            case 59:
                if(Confirm(L("开始新远征？","Start another expedition?"),L("返回远征准备界面。","Return to expedition preparation.")))
                {Lobby();RequestNew();}
                break;
            case 57:
                if(Confirm(run.practice?L("结束练习？","End practice?"):L("保存并退出？","Save and leave?"),Summary()))
                {
                    Pop();
                    store.Save(Capture());
                    if(store.Locked){afterSave=Lobby;Push(28);}else Lobby();
                }
                break;
            case 50:
                if(Confirm(L("保存并返回首页？","Save and return to modes?"),Summary()))
                {
                    Pop();
                    store.Save(Capture());
                    if(store.Locked){afterSave=Home;Push(28);}else Home();
                }
                break;
            case 51:WaveDetail(report.waves[reviewIndex]);break;
            case 49:
                if(Confirm(L("回到首页？","Return to modes?"),L("仅保留上次成功写入的进度，放弃本次未保存的变更。","Discard the unsaved changes and keep the last successful save?")))Home();
                break;
            case 28:
                if(Window(L("远征存档","Expedition save"),936,556))return;
                Txt(331,249,778,238,ErrorText(store.Error??store.Warning)+(store.Locked?"    "+Source(store.PendingAction):"")+"\n"+Summary()+"\n"+
                    (store.Locked?L("写入失败。保留现场，重试同一笔操作。","Write failed. Retry the pending operation."):store.Warning?.StartsWith("E-BACKUP")==true?L("已选择可用记录，可能损失最近操作。","Using the available record. Recent actions may be lost."):""),23);
                if(store.Locked&&Link(new Rect(506,600,428,55),L("安全返回首页","Return to modes")))Push(49);
                if(LightButton(new Rect(331,510,367,69),L("留在现场","Stay"),run!=null||!store.Locked))Back();
                if(Btn(738,510,367,69,store.Locked?L("重试写入","Retry"):L("继续","Continue"),true,true))
                {
                    if(!store.Locked)Back();
                    else if(store.Retry()){Pop();var then=afterSave;afterSave=null;then?.Invoke();}
                }
                break;
            case 29:case 30:Results();break;
            case 31:Review();break;
            case 32:Study();break;
            case 33:Codex();break;
            case 34:History();break;
            case 35:Practice();break;
            case 36:Settings();break;
            case 43:
                if(Confirm(L("重置研习","Reset research"),L("返还精华，保留永久天赋 +","Refund, keep talents +")+profile.paid))Send("reset",g=>g.Study(-1),Pop);
                break;
            case 45:CodexDetail();break;
        }
    }
    void Study()
    {
        skin.Page(L("永久研习","Research"),"",L("累计精华 ","Lifetime ")+profile.lifetime);
        Left(151,167,516,50,L("基础研习","Foundations"),27,0x432512,true);
        Stamp(new Rect(1056,166,233,49),0,L("研习精华　","Essence  ")+profile.essence);
        Left(151,487,411,53,L("天赋研习","Talents"),27,0x432512,true);
        Txt(740,487,549,53,L("永久解锁","Permanent unlocks"),20,0x654120,TextAnchor.MiddleRight);
        for(int i=0;i<=book.research.Length;i++)
        {
            int n=i;
            bool talentEntry=i==book.research.Length;
            const string key="T06";
            int lv=talentEntry?0:profile.research[i];
            int cost=talentEntry?(profile.unlocked.Contains(key)?0:book.Get(key).unlockEssence):
                lv<book.research[i].price.Length?book.research[i].price[lv]:0;
            bool buy=cost>0&&profile.essence>=cost;
            string status=cost==0?(talentEntry?L("已解锁","Unlocked"):L("满级","Max level")):
                (talentEntry?L("解锁 · ","Unlock · "):L("研习 ","Study "))+cost;
            if(cost>profile.essence)status+=L(" · 差 "," · Need ")+(cost-profile.essence);
            if(talentEntry)
            {
                skin.Plate(new Rect(151,551,1138,97));
                IconFor(new Rect(173,572,55,55),key);
                Left(250,571,186,55,Title(key),24,0x472914,true);
                Left(441,561,555,77,Effect(key),20);
                if(Btn(1022,572,233,53,status,buy,false,20))Send("study",g=>g.Study(n));
                continue;
            }
            int x=151+i*579;
            var item=book.research[i];
            skin.Plate(new Rect(x,230,559,248));
            skin.Badge(new Rect(x+249,252,62,62),i==0?21:2);
            string title=L(item.name,i==0?"Foundation":"Vitality");
            Txt(x+14,319,531,45,title+"    "+lv+"/"+item.price.Length,28,0x412711,TextAnchor.MiddleCenter,true);
            Txt(x+14,365,531,39,L(item.effect,i==0?"+5 starting gold per level":"+1 max HP per level"),20);
            if(Btn(x+157,409,245,53,status,buy,false,20)){Send("study",g=>g.Study(n));return;}
        }
        Left(155,658,843,51,L("仅对新远征生效，重置不回收天赋。预计返还 ","New runs only. Talents stay unlocked. Refund ")+profile.paid,19);
        if(LightButton(new Rect(1092,654,197,59),L("重置研习","Reset"),profile.paid>0))Push(43);
    }
    void BookPager(ref int n,int count,int per,float x,float y)
    {
        int total=Max(1,(count+per-1)/per);
        n=Mathf.Clamp(n,0,total-1);
        if(total<=1)return;
        if(Chip(new Rect(x,y,57,47),"‹",false,n>0))n--;
        Txt(x+57,y,121,47,(n+1)+" / "+total,21);
        if(Chip(new Rect(x+178,y,57,47),"›",false,n+1<total))n++;
    }
    void Codex()
    {
        skin.Page(L("战术图鉴","Codex"),L("已发现 ","Seen ")+profile.seen.Count(k=>book.Get(k)!=null||Catalog.Kinds.Contains(k)||IsEnemyEntry(k)),L("详情可查看全部数值","Open an entry for all stats"));
        string[] group={"tower","waveModifiers","eliteAffixes","talents","enemy"};
        string[] labels={"塔种","波间状态","词缀","天赋","怪物"};
        string[] english={"Towers","Modifiers","Affixes","Talents","Enemies"};
        for(int n=0;n<group.Length;n++)
        {
            int count=n==0?Catalog.Kinds.Length:n==4?book.units.Length:book.cards.Count(c=>c.family==group[n]);
            if(Chip(new Rect(150+n*230,188,219,52),L(labels[n],english[n])+" "+count,n==tab)){tab=n;index=0;search="";GUI.FocusControl(null);}
        }
        var input=new GUIStyle(GUI.skin.textField){font=bodyFont?bodyFont:font,fontSize=21,alignment=TextAnchor.MiddleLeft};
        ModeSkin.SetTextColor(input,input.normal.textColor);
        Left(158,657,182,52,L("检索编号或名称","Search ID or name"),18);
        string value=GUI.TextField(new Rect(345,657,348,49),search,40,input);
        if(value!=search){search=value;index=0;}
        var list=tab==0?Catalog.Kinds.ToList():tab==4?Enumerable.Range(0,book.units.Length).Select(n=>"U"+n).ToList():book.cards.Where(c=>c.family==group[tab]).Select(c=>c.id).ToList();
        if(!string.IsNullOrWhiteSpace(search))list.RemoveAll(k=>(k+Title(k)+Effect(k)+CategoryText(k)).IndexOf(search.Trim(),StringComparison.OrdinalIgnoreCase)<0);
        BookPager(ref index,list.Count,6,1048,657);
        skin.Plate(new Rect(150,254,1140,387));
        if(list.Count==0)Txt(271,320,898,168,L("未找到相符的条目","No matching entries"),27);
        for(int i=index*6;i<Min(list.Count,index*6+6);i++)
        {
            string id=list[i];int y=273+i%6*57;
            var rect=new Rect(169,y,1100,57);
            string valueText=Effect(id);
            if(tab==0)
            {
                var t=book.Stats(id);
                valueText=L(t.rule,Words.Role(id))+L(" · 三级伤害 "," · DMG ")+string.Join(" / ",Enumerable.Range(1,3).Select(lv=>book.Stats(id,lv).damage))+
                    L("，射程 "," · Range ")+string.Join(" / ",Enumerable.Range(1,3).Select(lv=>book.Stats(id,lv).radiusCells));
            }
            Left(181,y,84,57,id,17,0x755634,true);
            Left(270,y,205,57,Title(id),21,0x4a2d1a,true);
            Tag(new Rect(479,y+11,152,35),tab==0?book.Stats(id).cost+L(" 金"," G"):Discovery(id));
            Left(648,y+3,580,51,valueText,18);
            Txt(1233,y,26,57,"›",24,0x006251);
            if(i%6<5)Fill(new Rect(174,y+56,1089,1),Ink(0xd6bf94));
            if(Hit(rect)){detail=id;GUI.FocusControl(null);OpenReading(45);}
        }
    }
    void History()
    {
        skin.Page(L("历史战绩","History"),L("首通地图 ","Maps cleared ")+profile.best.Count+"/30",L("累计精华 ","Lifetime ")+profile.lifetime);
        Left(151,161,422,48,L("最近的远征","Recent expeditions"),27,0x432512,true);
        BookPager(ref historyIndex,profile.history.Count,4,574,157);
        Stamp(new Rect(1036,158,254,49),0,L("最高难度　","Best  ")+(profile.bestDifficulty<0?"—":DifficultyText(profile.bestDifficulty)));
        if(profile.history.Count==0)Txt(238,281,964,220,L("尚无战绩，结算后可在此复盘","No records yet. Completed runs appear here."),27);
        for(int i=historyIndex*4;i<Min(profile.history.Count,historyIndex*4+4);i++)
        {
            var a=profile.history[i];var last=a.waves.LastOrDefault();
            var map=book.Find(last?.map);
            int y=224+i%4*111;
            var r=new Rect(151,y,1138,96);skin.Plate(r);
            skin.Badge(new Rect(170,y+17,62,62),a.result=="win"?0:a.result=="abandon"?8:20);
            Left(243,y,149,96,Source(a.result),24,0x442b15,true);
            Left(399,y,438,96,DifficultyText(a.difficulty)+"  ·  "+(map==null?"—":MapName(map))+"    "+(last?.wave??0)+"/10   +"+a.earned,21);
            if(last!=null)
            {
                int j=0;foreach(string k in last.byTower.Keys.Where(Catalog.Kinds.Contains).Take(3))
                    IconFor(new Rect(910+67*j++,y+15,66,66),k);
                Txt(1117,y,153,96,L("复盘   ›","Review  ›"),21,0x075e51,TextAnchor.MiddleCenter,true);
                if(Hit(r)){report=a;reviewIndex=notesIndex=0;Push(31);}
            }
        }
        Left(151,660,423,49,L("按时间倒序，最多保留 30 局。","Newest first · Up to 30 runs."),19);
        if(Link(new Rect(811,656,198,55),L("地图最佳","Map records")))Push(35);
        if(Btn(1048,652,241,63,L("指定地图练习","Map practice"),profile.practiceOpen,true))Push(35);
    }
    string Recorded(string id)=>id==null?L("首波无临时状态","No wave modifier"):Title(id)+"   "+Effect(id);
    void Review()
    {
        skin.Page(L("逐波复盘","Wave log"),DifficultyText(report.difficulty),L("局种子 ","Seed ")+report.seed);
        int old=reviewIndex;
        int pos=0;
        foreach(var chapter in report.waves.GroupBy(item=>item.map))
        {
            int first=report.waves.FindIndex(item=>item.map==chapter.Key);
            var m=book.Find(chapter.Key);
            if(Chip(new Rect(150+pos++*384,176,372,50),m==null?chapter.Key:ChapterName(m.chapter),report.waves[reviewIndex].map==chapter.Key))reviewIndex=first;
        }
        string current=report.waves[reviewIndex].map;
        for(int i=1;i<=10;i++)
        {
            int idx=report.waves.FindIndex(item=>item.map==current&&item.wave==i);
            if(Chip(new Rect(150+(i-1)*115,241,104,50),i.ToString("00"),idx==reviewIndex,idx>=0))reviewIndex=idx;
        }
        if(old!=reviewIndex){notesIndex=0;reading=Vector2.zero;}
        var w=report.waves[reviewIndex];
        skin.Plate(new Rect(150,310,560,327));skin.Plate(new Rect(729,310,560,327));
        Left(174,322,494,55,L("第 ","Wave ")+w.wave+L(" 波   ","    ")+(w.wave==10?L("首领","Boss"):w.clear?L("已守住","Clear"):Source(report.result)),26,0x4b2e1b,true);
        StatRow(174,378,509,L("我方防御塔","Towers"),Title(w.tower));
        StatRow(174,435,509,L("来袭怪物","Enemies"),Title(w.monster));
        StatRow(174,492,509,L("本波漏怪","Leaks"),w.leaks+L(" 只",""));
        var map=book.Find(w.map);
        if(map!=null)
        {
            var formation=new List<Tower>();
            foreach(var token in (w.formation??"").Split(' '))
            {
                var parts=token.Split('@','(');
                if(parts.Length>=2&&parts[0].Length>=3&&int.TryParse(parts[1],out int c)&&c>=0&&c<map.width*map.height&&Catalog.Kinds.Contains(parts[0].Substring(0,2)))
                    formation.Add(new Tower{cell=c,kind=parts[0].Substring(0,2)});
            }
            float size=Min(493f/map.width,190f/map.height);
            Mini(map,1009-map.width*.5f*size,422-map.height*.5f*size,size,formation);
            Txt(750,522,518,41,StageName(map)+L("   ·   开波阵型","   ·   Opening formation"),19);
        }
        if(Link(new Rect(780,564,459,56),L("属性、敌群与行动明细  ›","Stats, enemies and actions  ›"))){reading=Vector2.zero;Push(51);}
        Left(151,657,808,52,L("只记录实际参与的波次。","Only waves played are shown."),19);
        if(Btn(974,652,315,61,report.version==book.version?L("同种子练习","Replay seed"):L("规则版本不兼容","Version mismatch"),report.version==book.version&&report.starts.ContainsKey(w.map)))
        {
            store=new ExpeditionStore(ModePort.Folder,book,profile);
            Flow("replay",g=>g.Replay(report.starts[w.map]));
        }
    }
    void WaveDetail(Log w)
    {
        skin.Page(L("波次详情","Details"),w.map+"  ·  "+w.wave+"/10",L("用时 ","Time ")+w.ticks/FTProject.BattleClock.TicksPerSecond+"s");
        string enemies=w.counts==null?"—":string.Join("   ",w.counts.Select((n,i)=>UnitName(i==6?6+(int.Parse(w.map.Substring(1))-1)/10:i)+" ×"+n));
        string stats=Recorded(w.tower)+"\n"+Recorded(w.monster)+"\n"+
            enemies+"\n"+
            L("伤害 ","Damage ")+w.damage.ToString("F1")+L("   控制 ","   Control ")+w.control.ToString("F1")+"s   "+L("生命 ","HP ")+w.life+
            L("   地面 / 飞行漏怪 ","   Ground / air leaks ")+w.groundLeaks+" / "+w.airLeaks+L("   建造金 ","   Gold ")+w.startGold+" → "+w.gold+"\n"+
            string.Join("  ",w.byTower.Select(p=>Title(p.Key)+" "+p.Value.ToString("F0")))+"\n"+
            L("塔 等级@格号(实付)   ","Tower level@cell(paid)   ")+FormationText(w.formation);
        ReadText(new Rect(159,174,1125,244),stats);
        Left(163,423,798,54,L("时间与操作","Time and action"),20,0x4b2d17,true);
        BookPager(ref notesIndex,w.notes.Count,6,1038,427);
        skin.Plate(new Rect(151,484,1138,208));
        Left(173,492,1092,192,string.Join("\n",w.notes.Skip(notesIndex*6).Take(6).Select(NoteText)),20);
    }
    void Practice()
    {
        skin.Page(L("地图练习","Map practice"),L("全部地图","All maps"),L("可选 ","Maps ")+book.maps.Length);
        for(int i=0;i<3;i++)
        {
            string name=ChapterName(i+1);int delimiter=name.IndexOfAny(new[]{'　',' '});
            if(Chip(new Rect(151+i*384,188,373,52),name.Substring(delimiter+1).Trim(),practiceIndex/10==i))practiceIndex=i*10;
        }
        for(int i=0;i<10;i++)
        {
            int n=practiceIndex/10*10+i;
            if(Chip(new Rect(754+i%5*110,281+i/5*59,100,49),MapName(book.maps[n]),n==practiceIndex))practiceIndex=n;
        }
        var m=book.maps[practiceIndex];
        skin.Plate(new Rect(151,255,585,365));
        Txt(173,268,541,59,StageName(m),33,0x523719,TextAnchor.MiddleCenter,true);
        float scale=Min(504f/m.width,215f/m.height);
        Mini(m,443-m.width*.5f*scale,448-m.height*.5f*scale,scale);
        Txt(174,562,539,52,L(m.hint,MapHint(m)),18);
        string best=profile.best.TryGetValue(m.id,out var record)?DifficultyText(record.difficulty)+L("   漏怪 ","   Leaks ")+record.leaks+"   "+record.ticks/FTProject.BattleClock.TicksPerSecond+"s":"—";
        skin.Plate(new Rect(754,404,536,211));
        void Row(int i,string label,string data)
        {
            int y=411+i*49;
            Left(775,y,175,48,label,21);
            Txt(949,y,315,48,data,22,0x442716,TextAnchor.MiddleRight,true);
            if(i<3)Fill(new Rect(774,y+48,491,1),Ink(0xd5ba89));
        }
        Row(0,L("首领","Boss"),UnitName(5+m.chapter));Row(1,L("初始建造金","Starting gold"),m.baseGold.ToString());
        Row(2,L("练习波次","Waves"),"10");Row(3,L("地图最佳","Best"),best);
        Left(155,653,848,57,profile.practiceOpen?L("练习不获得精华，不覆盖远征存档。","No essence earned. Expedition progress is preserved."):L("首次通关后开放练习。","Win an expedition to unlock practice."),19);
        if(Btn(1051,651,238,65,L("开始练习","Practice"),profile.practiceOpen,true)){practiceHistory=stack.Contains(34);practiceMap=m.id;NewDraft();}
    }
}
}
