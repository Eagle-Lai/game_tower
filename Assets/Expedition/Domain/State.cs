using FTProject;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using Newtonsoft.Json;

namespace Songfeng
{
public sealed class Archive
{
    public long revision;
    public int bestDifficulty=-1;
    public int essence,lifetime,difficulty=1,paid;
    public int[] research=new int[2],visits=new int[3];
    public HashSet<string> unlocked=new HashSet<string>{"T01","T02"}, seen=new HashSet<string>(), owned=new HashSet<string>(), settled=new HashSet<string>();
    public Dictionary<string,Best> best=new Dictionary<string,Best>();
    public List<Report> history=new List<Report>();
    public Run active;
    // Stored with the full save, never in the per-tick delta or nested inside a Run.
    public Dictionary<int,WaveBoundary> boundaries=new Dictionary<int,WaveBoundary>();
    public string viewState;
    public bool practiceOpen;
    public List<string> journal=new List<string>();
}
public sealed class WaveBoundary
{
    public string run, map, state;
    public int wave, logs, cleared, elites;
}
public sealed class Best { public int difficulty,leaks=int.MaxValue,ticks=int.MaxValue; }
public sealed class Report
{
    public string id,seed,result,version,talent;
    public int difficulty,earned,cleared,elites,chapters,regularEssence,firstEssence;
    public bool practice,bossEscaped;
    public List<Log> waves=new List<Log>();
    public Dictionary<string,string> starts=new Dictionary<string,string>();
}
public sealed class Log
{
    public string map,tower,monster,formation;
    public double damage,control;
    public int startGold,airLeaks,groundLeaks;
    public int[] counts;
    public Dictionary<string,double> byTower=new Dictionary<string,double>();
    public int wave,ticks,leaks,total,gold,life;
    public bool clear;
    public List<string> notes=new List<string>();
}
public sealed class Route
{
    public string map;
    public bool risk;
    public string[] first,second;
}
// 波间预告和选择随进度保存，开波前不进入实际战斗属性。
public sealed class WaveDraft
{
    public const int ChoiceSeconds=30;
    // 随本轮候选保存。旧档没有计时字段时从完整时限开始。
    public double remainingSeconds=ChoiceSeconds;
    public int wave;
    public string map,enemy,selected;
    public string[] towers;

    public bool Valid(Catalog book,Run run)=>MatchesWave(book,run)&&SameSign;
    internal bool SameSign=>towers.All(id=>id[1]==towers[0][1]);

    internal bool MatchesWave(Catalog book,Run run)
    {
        return remainingSeconds>=0&&remainingSeconds<=ChoiceSeconds
            &&map==run.map&&wave==run.wave&&wave>=2&&wave<=10&&book.IsModifier(enemy,'M')
            &&towers?.Length==3&&towers.Distinct().Count()==3&&towers.All(id=>book.IsModifier(id,'T'))
            &&(run.phase=="reveal"?selected==null:run.phase=="ready"&&towers.Contains(selected));
    }
}
public sealed class Run
{
    public WaveDraft draft;
    public string id,seed,talent,map,phase,version,weather,wind;
    public int chapter=1,difficulty,life,maxLife,gold,wave=1,tick,next,extraCount,leaks;
    public int[] research;
    public bool practice,risk,elite,king;
    public List<string> loadout=new List<string>();
    // 旧档只取初始三塔。此入口只读，保存时不再写出旧字段。
    [JsonIgnore] internal bool imported;
    [JsonProperty("permits")]
    List<string> InitialTowers
    {
        set
        {
            if(loadout.Count!=0||value==null)return;
            loadout=value.Take(3).ToList();
            imported=true;
        }
    }
    public List<Route> routes=new List<Route>();
    public List<Tower> towers=new List<Tower>();
    public List<Mob> mobs=new List<Mob>();
    public List<Spawn> pending=new List<Spawn>();
    public List<Shot> shots=new List<Shot>();
    public List<int> path;
    public Report report=new Report();
    public Log log=new Log();
}
public sealed class Tower
{
    public int id,cell,grade=1,paid,target,beats;
    public string kind;
    [JsonIgnore] public AttackMode Mode=>TowerRoster.FromCode(kind);
    public double cd,locked,angle,slow;
    public bool changed=true;
    public Point p;
    public Tower Copy()=> (Tower)MemberwiseClone();
}
public sealed class Spawn
{
    public int type,id;
    public double at,health=1;
    public bool extra;
    public Point p;
}
public sealed class Mob
{
    public int id,type,step,hits,phase,regen,heals,drain;
    public bool extra,air,half,arrived,dead;
    public Point p;
    public double hp,max,shield,born,angle,distance,progress,remaining,stop,slow;
    public List<int> path;
    public Dictionary<string,double> marks=new Dictionary<string,double>();
    public bool Has(string key,double now)=>marks.TryGetValue(key,out double until)&&until>now;
    public void Buff(string key,double until)=>marks[key]=until;
}
public sealed class Shot
{
    public Tower tower;
    public int id,target;
    public Point pos,aim;
    public double created,due,radius,speed,range,damage,crit,angle,penetration;
}
// The renderer consumes only the last completed simulation step. Never persisted.
public struct VisualNotice
{
    public string action,kind;
    public Point from,to;
    public int actor,target,type,level,beat;
    public bool air,critical;
    public double value,radius,angle,distance;
}
public sealed partial class Game
{
    public readonly List<VisualNotice> visuals=new List<VisualNotice>(32);
    void Visual(string action,Mob m,Tower t=null,double value=0,bool critical=false)
    {
        // A defeat also retires a pooled model, even if the effect budget was exhausted.
        if(visuals.Count>=128&&action!="defeat")return;
        visuals.Add(new VisualNotice{action=action,actor=t?.id??0,kind=t?.kind,level=t?.grade??1,
            from=t?.p??m.p,to=m.p,beat=t?.beats??0,target=m.id,air=m.air,type=m.type,value=value,critical=critical,
            angle=m.angle,distance=m.distance});
    }
    public readonly Catalog book;
    public Archive profile;
    public Run r=>profile.active;
    public Report Result;
    public Map map=>book.Find(r.map);
    public Wave Row=>map.waveNumbers[r.wave-1];
    public bool Fighting=>r?.phase=="fight";
    public string TowerModifier=>Fighting?r.weather:r?.draft?.selected;
    public string EnemyModifier=>Fighting?r.wind:r?.draft?.enemy;
    public bool Editable=>r!=null&&(Fighting||r.phase=="ready");
    public double Now=>r.tick/(double)BattleClock.TicksPerSecond;
    public Game(Catalog b,Archive a){book=b;profile=a;}
    public static void Require(bool condition,string key="E-PHASE"){if(!condition)throw new InvalidOperationException(key);}
    public int Roll(string key,int limit)=>Dice.Draw(r.seed+"/"+r.chapter+"/"+r.map+"/"+r.wave+"/"+key,limit);
    void Note(string s)=>r.log.notes.Add(r.tick+" "+s);
    public Tower TowerAt(int cell)=>r.towers.Find(t=>t.cell==cell);
    public Tower Find(int id)=>r.towers.Find(t=>t.id==id);
    public Mob Enemy(int id){foreach(var m in r.mobs)if(m.id==id&&!m.dead)return m;return null;}
    public static double Clamp(double v,double min,double max)=>Max(min,Min(max,v));
    void Change(string source,int gold)
    {
        Require(r.gold+gold>=0,"E-BALANCE");
        int before=r.gold;
        r.gold=Min(9999,r.gold+gold);
        Note(source+" "+before+" → "+r.gold);
    }
    void Seen(string id,bool got=false)
    {
        if(r.practice||id==null)return;
        profile.seen.Add(id);if(got)profile.owned.Add(id);
    }
}
}
