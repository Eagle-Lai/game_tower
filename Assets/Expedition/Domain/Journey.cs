using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using Newtonsoft.Json;

namespace Songfeng
{
public sealed partial class Game
{
    public void Start(int difficulty,string talent,List<string> kinds,string practiceMap=null,string seed=null)
    {
        Require(r==null&&difficulty>=0&&difficulty<=profile.difficulty&&Catalog.Talents.Contains(talent)&&profile.unlocked.Contains(talent)&&Catalog.ValidLoadout(kinds));
        profile.active=new Run{id=Guid.NewGuid().ToString("N"),seed=seed??Guid.NewGuid().ToString("N"),version=book.version,practice=practiceMap!=null,loadout=new List<string>(kinds),difficulty=difficulty,talent=talent,research=(int[])profile.research.Clone()};
        r.report=new Report{id=r.id,seed=r.seed,talent=talent,version=r.version,difficulty=difficulty};
        r.life=r.maxLife=StartingLife(r);
        if(r.practice)r.chapter=book.Find(practiceMap).chapter;
        Routes(practiceMap);
        if(r.practice)Enter(practiceMap);
    }
    public void Refit(int difficulty,string talent,List<string> kinds)
    {
        Require(r.phase=="route"&&r.chapter==1&&r.map==null);
        var old=r;
        profile.active=null;
        Start(difficulty,talent,kinds,null,old.seed);
        r.routes=old.routes;r.id=r.report.id=old.id;r.research=old.research;
        r.life=r.maxLife=r.maxLife-profile.research[1]+old.research[1];
    }
    string[] Affixes(string key)
    {
        var pool=book.cards.Where(c=>c.family=="eliteAffixes").ToList();
        var selected=new List<string>();
        while(selected.Count<r.chapter)
        {
            var c=pool[Roll("affix/"+key+"/"+selected.Count,pool.Count)];
            selected.Add(c.id);
            pool.RemoveAll(x=>x.group==c.group||c.id=="F12"&&x.id=="F13"||c.id=="F13"&&x.id=="F12");
        }
        return selected.ToArray();
    }
    void Routes(string chosen=null)
    {
        r.phase="route";r.routes.Clear();
        var pool=book.maps.Where(m=>m.chapter==r.chapter).Select(m=>m.id).ToList();
        int visit=profile.visits[r.chapter-1]+1;
        var fresh=pool.Where(id=>!profile.best.ContainsKey(id)).ToList();
        bool first=visit==1&&r.chapter==1;
        string a=chosen??(first?"L01":visit%3==0&&fresh.Count>0?fresh[Roll("fresh",fresh.Count)]:pool[Roll("first",pool.Count)]);
        pool.Remove(a);
        string b=pool[Roll("second",pool.Count)];
        bool swap=!first&&chosen==null&&Roll("risk",2)==1;
        foreach(string key in new[]{swap?b:a,swap?a:b})
        {
            r.routes.Add(new Route{map=key,risk=r.routes.Count>0,first=Affixes(key+"/5"),second=Affixes(key+"/8")});
            if(chosen!=null)break;
        }
    }
    int StartingLife(Run run)=>20+book.difficulty[run.difficulty].lifeBonus+(run.talent=="T02"?4:0)+run.research[1];
    public int StartingGold(Map stage)=>stage.baseGold+(r.talent=="T01"?20:0)+r.research[0]*5;
    public void Enter(string key)
    {
        Require(r.phase=="route"&&r.routes.Any(x=>x.map==key));
        profile.boundaries.Clear();
        r.map=key;r.risk=r.routes.First(x=>x.map==key).risk;
        if(!r.practice)profile.visits[r.chapter-1]++;
        r.wave=1;r.tick=0;r.towers.Clear();
        r.path=map.Path(map.Start);
        r.gold=0;
        r.draft=null;
        r.weather=r.wind=null;
        r.log=new Log();
        Change("Start",StartingGold(map));
        r.phase="ready";
        PlanWave();
        foreach(var id in Elite(5))Seen(id);
        if(r.risk)foreach(var id in Elite(8))Seen(id);
        Seen(r.talent,true);
        foreach(string kind in r.loadout)Seen(kind,true);
        if(!r.practice)
        {
            var starts=r.report.starts;
            r.report.starts=null;
            var earlier=r.report.waves;
            r.report.waves=new List<Log>();
            var snapshot=JsonConvert.SerializeObject(r);
            r.report.waves=earlier;
            r.report.starts=starts;starts[key]=snapshot;
        }
        RememberBoundary(0);
    }
    public void Replay(string snapshot)
    {
        var restored=ReadStart(snapshot);
        restored.id=restored.report.id=Guid.NewGuid().ToString("N");
        restored.practice=true;
        profile.active=restored;
        profile.boundaries.Clear();
        RememberBoundary(0);
    }
    public string[] Elite(int wave)
    {
        var route=r.routes.First(x=>x.map==r.map);
        return wave==5?route.first:route.second;
    }
    void PrepareModifiers(string lastTower,string lastEnemy)
    {
        r.draft=new WaveDraft{
            map=r.map,wave=r.wave,
            enemy=Dice.Side(r.seed,r.chapter,r.map,r.wave,"M",lastEnemy),
            towers=Dice.TowerChoices(r.seed,r.chapter,r.map,r.wave,lastTower)
        };
        r.weather=r.wind=null;
        r.phase="reveal";
        Seen(r.draft.enemy);
        foreach(string id in r.draft.towers)Seen(id);
    }

    // 仅推进选择时间。到期后的决定与手选走同一笔存档提交。
    public bool AdvanceWaveChoice(double realSeconds)
    {
        if(r?.phase!="reveal"||r.draft==null||realSeconds<0||double.IsNaN(realSeconds)||double.IsInfinity(realSeconds))return false;
        var draft=r.draft;
        draft.remainingSeconds=Max(0,draft.remainingSeconds-realSeconds);
        return draft.remainingSeconds==0;
    }
    public void SelectWaveEffect(string id)=>ChooseWaveEffect(id,false);
    public void SelectExpiredWaveEffect()=>ChooseWaveEffect(null,true);
    void ChooseWaveEffect(string id,bool expired)
    {
        var draft=r.draft;
        Require(r.phase=="reveal"&&draft!=null&&draft.Valid(book,r)&&expired==(draft.remainingSeconds==0));
        if(expired)id=draft.towers[Roll("waveChoice/timeout",draft.towers.Length)];
        else Require(draft.towers.Contains(id));
        draft.selected=id;
        r.phase="ready";
    }
    double V(string id,int index=0)=>Fighting&&(r.weather==id||r.wind==id)?book.Get(id).values[index]:0;
    // Slot zero is the chapter entrance. Positive slots are the exact paid
    // formation and chosen modifiers immediately before the respective wave.
    void RememberBoundary(int slot)
    {
        var report = r.report;
        try
        {
            r.report = null;
            profile.boundaries[slot] = new WaveBoundary
            {
                run = r.id, map = r.map, wave = r.wave, logs = report.waves.Count,
                cleared = report.cleared, elites = report.elites, state = JsonConvert.SerializeObject(r)
            };
        }
        finally { r.report = report; }
    }

    public bool CanRewind(int slot) => Editable && slot >= 0 && slot <= r.wave &&
        profile.boundaries.TryGetValue(slot, out var b) && b != null && b.run == r.id && b.map == r.map &&
        b.wave == Max(1, slot) && b.logs >= 0 && b.logs <= r.report.waves.Count;

    public void Rewind(int slot)
    {
        Require(CanRewind(slot));
        var b = profile.boundaries[slot];
        var restored = JsonConvert.DeserializeObject<Run>(b.state);
        Require(restored != null && restored.id == r.id && restored.map == r.map &&
            restored.wave == b.wave && restored.phase == "ready" && restored.version == book.version &&
            restored.practice == r.practice && restored.loadout.SequenceEqual(r.loadout), "E-RUN");
        var report = r.report;
        report.waves.RemoveRange(b.logs, report.waves.Count - b.logs);
        report.cleared = b.cleared;
        report.elites = b.elites;
        restored.report = report;
        profile.active = restored;
        profile.viewState = null;
        foreach (int key in profile.boundaries.Keys.Where(k => k > slot).ToArray()) profile.boundaries.Remove(key);
    }

    public void Begin()
    {
        Require(Editable&&!Fighting);
        var draft=r.draft;
        Require(r.wave==1?draft==null:draft!=null&&draft.Valid(book,r));
        RememberBoundary(r.wave);
        r.weather=draft?.selected;
        r.wind=draft?.enemy;
        r.draft=null;
        profile.viewState=null;
        r.phase="fight";r.tick=0;r.king=r.elite=false;r.leaks=r.extraCount=0;
        r.log.startGold=r.gold;r.log.counts=(int[])Row.counts.Clone();
        if(r.wave==8&&r.risk)r.log.counts[5]++;
        r.log.tower=r.weather;r.log.monster=r.wind;
        r.log.wave=r.wave;r.log.map=r.map;r.log.total=r.pending.Count;
        r.log.formation=string.Join(" ",r.towers.Select(t=>t.kind+t.grade+"@"+t.cell+"("+t.paid+")"));
        foreach(var t in r.towers)ResetTower(t);
    }
    static void ResetTower(Tower t)
    {
        t.cd=t.locked=t.slow=0;
        t.target=t.beats=0;t.changed=true;
    }
    void Record(bool clear)
    {
        var l=r.log;l.clear=clear;l.ticks=r.tick;l.leaks=r.leaks;l.life=r.life;l.gold=r.gold;
        r.report.waves.Add(l);
    }
    void EndWave()
    {
        var report=r.report;
        Change("Clear",Row.clearGold);
        report.cleared++;
        if(r.elite)report.elites++;
        r.shots.Clear();
        Record(true);
        r.weather=r.wind=null;

        if(r.wave==map.waveNumbers.Length)
        {
            report.chapters++;
            if(r.chapter==3||r.practice){Finish("win");return;}
            r.phase="chapter";
            return;
        }

        var previous=r.log;
        r.wave++;r.tick=0;r.log=new Log();
        foreach(var t in r.towers)ResetTower(t);
        PrepareModifiers(previous.tower,previous.monster);
        PlanWave();
    }
    public void NextChapter()
    {
        Require(r.phase=="chapter"&&!r.practice&&r.chapter<3);
        profile.viewState=null;
        r.weather=r.wind=null;
        r.chapter++;
        Routes();
    }
    public void Finish(string reason)
    {
        Require(r!=null&&!profile.settled.Contains(r.id));
        if(Fighting&&reason!="win"&&!r.report.waves.Contains(r.log))Record(false);
        var report=r.report;report.result=reason;Result=report;
        report.practice=r.practice;
        if(!r.practice)
        {
            int first=0;
            foreach(var group in report.waves.GroupBy(l=>l.map))
            {
                if(!group.Any(l=>l.wave==10&&l.clear))continue;
                if(!profile.best.TryGetValue(group.Key,out var best)){first++;best=profile.best[group.Key]=new Best();}
                best.leaks=Min(best.leaks,group.Sum(l=>l.leaks));best.ticks=Min(best.ticks,group.Sum(l=>l.ticks));best.difficulty=Max(best.difficulty,r.difficulty);
            }
            var k=book.settle;
            report.regularEssence=(int)Floor((report.cleared*k[0]+report.elites*k[1]+report.chapters*k[2]+(reason=="win"?k[3]:0))*book.difficulty[r.difficulty].essence);
            report.firstEssence=first*k[4];
            report.earned=report.regularEssence+report.firstEssence;
            profile.essence+=report.earned;profile.lifetime+=report.earned;
            profile.history.Insert(0,report);if(profile.history.Count>30)profile.history.RemoveAt(30);
            profile.settled.Add(r.id);
            if(reason=="win")
            {
                profile.practiceOpen=true;
                profile.bestDifficulty=Max(profile.bestDifficulty,r.difficulty);
                if(r.difficulty==profile.difficulty&&profile.difficulty<4)profile.difficulty++;
            }
        }
        profile.boundaries.Clear();
        profile.active=null;profile.viewState=null;
    }
    public void Study(int i)
    {
        if(i<0){profile.essence+=profile.paid;profile.paid=0;profile.research=new int[book.research.Length];return;}
        if(i==book.research.Length)
        {
            const string key="T06";
            int price=book.Get(key).unlockEssence;
            Require(profile.essence>=price&&!profile.unlocked.Contains(key));
            profile.unlocked.Add(key);profile.essence-=price;return;
        }
        Require(i<book.research.Length&&profile.research[i]<book.research[i].price.Length);
        int cost=book.research[i].price[profile.research[i]];
        Require(profile.essence>=cost);profile.essence-=cost;profile.paid+=cost;profile.research[i]++;
    }
}
}
