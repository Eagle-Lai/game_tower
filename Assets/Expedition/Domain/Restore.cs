using FTProject;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using static System.Math;

namespace Songfeng
{
public sealed partial class Game
{
    // 在读档边界处理历史数据。游戏中的每次操作、重试写入都不再调用此处。
    internal void RestoreProfile()
    {
        var a=profile;
        a.boundaries ??= new Dictionary<int,WaveBoundary>();
        Require(a.research!=null&&a.research.Length>=book.research.Length,"E-PROFILE");
        if(a.research.Length>book.research.Length)a.research=a.research.Take(book.research.Length).ToArray();
        // 兼容等级已裁剪、实付总额仍含旧项目的存档。退款从实付中同步扣除。
        int spent=book.research.Select((item,i)=>item.price.Take(a.research[i]).Sum()).Sum();
        int refund=Max(0,a.paid-spent);
        a.paid-=refund;
        a.essence+=refund;
        a.unlocked.IntersectWith(Catalog.Talents);
        a.unlocked.UnionWith(Catalog.Talents.Where(id=>book.Get(id).unlockEssence==0));
        a.owned.RemoveWhere(id=>!Catalog.Kinds.Contains(id)&&!Catalog.Talents.Contains(id));
        a.seen.RemoveWhere(id=>!KnownEntry(id));
        a.journal.RemoveAll(line=>!CurrentAction(line));
        foreach(var report in a.history)RestoreReport(report);
        if(r==null){a.viewState=null;return;}
        RestoreReport(r.report);
        RestoreLog(r.log);
    }

    internal bool KnownEntry(string id)=>book.Get(id)!=null||Catalog.Kinds.Contains(id)||
        id!=null&&id.Length==2&&id[0]=='U'&&id[1]>='0'&&id[1]<'0'+book.units.Length;

    internal static bool CurrentAction(string line)
    {
        if(string.IsNullOrEmpty(line))return false;
        switch(line.Substring(line.LastIndexOf(' ')+1))
        {
            case "draft":case "route":case "start":case "build":case "sell":case "upgrade":
            case "rewind":case "waveChoice":case "chapter":case "abandon":case "study":case "reset":
            case "tick":case "suspend":case "retire":return true;
            default:return false;
        }
    }

    void RestoreReport(Report report)
    {
        if(!Catalog.Talents.Contains(report.talent))report.talent=null;
        foreach(var log in report.waves)RestoreLog(log);
        // 练习起点是嵌套的 JSON 字符串，外层反序列化不会过滤里面的字段。
        if(report.starts==null)report.starts=new Dictionary<string,string>();
        foreach(string key in report.starts.Keys.ToArray())
        {
            try
            {
                var start=ReadStart(report.starts[key]);
                Require(start.map==key,"E-MAP");
                report.starts[key]=JsonConvert.SerializeObject(start);
            }
            catch(Exception e) when(e is JsonException||e is InvalidOperationException)
            {
                // 无法使用的练习起点不影响已结算的战绩。
                report.starts.Remove(key);
            }
        }
    }

    Run ReadStart(string snapshot)
    {
        Require(!string.IsNullOrEmpty(snapshot),"E-RUN");
        var start=JsonConvert.DeserializeObject<Run>(snapshot);
        Require(start!=null&&start.version==book.version,"E-VERSION");
        Require(start.wave==1&&start.phase=="ready"&&book.Find(start.map)!=null&&
            start.towers?.Count==0&&start.pending?.Count>0&&start.research!=null&&start.loadout!=null&&
            start.routes!=null&&start.routes.Any(route=>route?.map==start.map),"E-RUN");
        RestoreOpening(start);
        start.report=new Report{id=start.id,seed=start.seed,version=start.version,difficulty=start.difficulty,talent=start.talent};
        start.mobs=new List<Mob>();start.shots=new List<Shot>();
        start.draft=null;
        start.weather=start.wind=null;
        if(start.imported)
        {
            // 按当前入场流程重建旧快照的预算、路径和第一波，保留原种子及实体编号起点。
            start.next=Max(0,start.next-start.pending.Count);
            start.phase="route";start.practice=true;
            new Game(book,new Archive{active=start}).Enter(start.map);
        }
        else RestoreLog(start.log);
        return start;
    }

    void RestoreOpening(Run run)
    {
        Require(run.difficulty>=0&&run.difficulty<book.difficulty.Length&&run.research.Length>=book.research.Length,"E-RUN");
        if(run.research.Length>book.research.Length)run.research=run.research.Take(book.research.Length).ToArray();
        Require(Catalog.ValidLoadout(run.loadout),"E-RUN");
        if(!Catalog.Talents.Contains(run.talent))run.talent=null;
        if(run.imported)
        {
            run.maxLife=StartingLife(run);
            run.life=Min(run.life,run.maxLife);
        }
    }

    // 复盘只读取当前战斗会写入的记录。旧的复合余额只保留建造金。
    static readonly Regex Balance=new Regex(@"^(\d+ (?:Start|Clear|KO \d+/\d+|Sell \d+|↑\d+|(?:GA|MI|GL|TE|FL|MO)@\d+) \d+)(?:/[^ ]+)? → (\d+)(?:/[^ ]+)?$");
    static readonly Regex Placement=new Regex(@"^(?:GA|MI|GL|TE|FL|MO)[1-3]@\d+\(\d+\)$");
    static readonly Regex BattleNote=new Regex(@"^\d+ (?:Boss (?:→ 0|[\d.,]+)|Leak [0-8] -\d+ HP \d+→\d+|\+[0-8] @[\d.,]+)$");
    void RestoreLog(Log log)
    {
        if(!book.IsModifier(log.tower,'T'))log.tower=null;
        if(!book.IsModifier(log.monster,'M'))log.monster=null;
        if(!string.IsNullOrEmpty(log.formation))
            log.formation=string.Join(" ",log.formation.Split(' ').Where(part=>Placement.IsMatch(part)));
        foreach(string key in log.byTower.Keys.Where(k=>!Catalog.Kinds.Contains(k)).ToArray())log.byTower.Remove(key);
        for(int i=log.notes.Count-1;i>=0;i--)
        {
            string line=log.notes[i]??"";
            var match=Balance.Match(line);
            if(match.Success)log.notes[i]=match.Groups[1].Value+" → "+match.Groups[2].Value;
            else if(!BattleNote.IsMatch(line))log.notes.RemoveAt(i);
        }
    }

    internal void RestoreRun()
    {
        if(r==null)return;
        RestoreOpening(r);
        r.report.talent=r.talent;
        var last=r.report.waves.LastOrDefault();
        bool cleared=r.wave==10&&last!=null&&last.map==r.map&&last.wave==10&&last.clear;
        if(r.phase=="route"||r.phase=="chapter"||cleared)
        {
            r.draft=null;r.weather=r.wind=null;
            r.towers.Clear();r.shots.Clear();r.mobs.Clear();r.pending.Clear();
            if(r.phase=="route")return;
            if(r.chapter==3||r.practice)Finish("win");
            else if(r.phase!="chapter")
            {
                // 已离开结算页的旧进度直接进入选路，不能再次记录第十波。
                r.phase="chapter";
                NextChapter();
            }
            return;
        }

        // 已超出出发阵容的实体不再参战。只返还仍在场的塔的实付金额。
        int refund=r.towers.Where(t=>!r.loadout.Contains(t.kind)).Sum(t=>t.paid);
        if(r.towers.RemoveAll(t=>!r.loadout.Contains(t.kind))>0)
        {
            r.gold=Min(9999,r.gold+refund);
            Reroute(map.Path(map.Start,r.towers));
            profile.viewState=null;
        }
        if(Fighting)
        {
            r.draft=null;
            if(r.wave==1||!book.IsModifier(r.weather,'T'))r.weather=null;
            if(r.wave==1||!book.IsModifier(r.wind,'M'))r.wind=null;
            r.log.tower=r.weather;r.log.monster=r.wind;
            RestoreCombat();
            return;
        }
        r.weather=r.wind=null;
        r.shots.Clear();r.mobs.Clear();
        if(r.wave==1)
        {
            r.phase="ready";r.draft=null;
            return;
        }
        var draft=r.draft;
        if(draft!=null&&draft.MatchesWave(book,r))
        {
            if(draft.SameSign)return;
            // 旧档只替换异类选项。已选时保留玩家决定，待选时以首张确定整组方向。
            string anchor=draft.selected??draft.towers[0];
            Dice.FillTowerChoices(r.seed,r.chapter,r.map,r.wave,last?.tower,draft.towers,anchor);
            if(draft.selected==null)foreach(string id in draft.towers)Seen(id);
        }
        else if(r.imported)
        {
            PrepareModifiers(last?.tower,last?.monster);
            profile.viewState=null;
        }
    }

    internal void RestoreDelta(Run baseline)
    {
        // 开波后的增量只能更新战况。阵容、开局属性和本波效果以完整档为准。
        r.talent=baseline.talent;r.research=baseline.research;r.maxLife=baseline.maxLife;
        r.weather=baseline.weather;r.wind=baseline.wind;
        r.report=baseline.report;
        RestoreLog(r.log);
        RestoreRun();
    }

    void RestoreCombat()
    {
        r.shots.RemoveAll(s=>!r.loadout.Contains(s.tower.kind));
        foreach(var mob in r.mobs)
        {
            foreach(string key in mob.marks.Keys.Where(k=>k!="MN16"&&k!="F14"&&k!="warn").ToArray())
                mob.marks.Remove(key);
            if(mob.type!=6)mob.stop=0;
            if(!r.imported)continue;
            bool reduced=mob.type==5&&r.wave==8||mob.extra&&mob.type==1&&Elite(r.wave).Contains("F13");
            double max=Health(mob.type,mob.extra,reduced?.8:1);
            if(mob.max<=0||mob.max==max)continue;
            mob.hp*=max/mob.max;
            mob.shield*=max/mob.max;
            mob.max=max;
        }
        if(!r.imported)return;
        // 正常保存点只有追踪弹与延时落弹能跨步，每座塔最多一枚。
        var inFlight=new HashSet<int>();
        r.shots.RemoveAll(s=>!s.tower.Mode.HasFlight()||!inFlight.Add(s.tower.id));
        foreach(var t in r.towers)
        {
            t.slow=t.Mode==AttackMode.Glue&&t.slow>0?book.Stats(t.kind,t.grade).special*.01:0;
            t.cd=Min(t.cd,Interval(t));
        }
        foreach(var shot in r.shots)
        {
            var t=shot.tower;
            shot.range=Range(t);
            Snapshot(t,shot,book.Stats(t.kind,t.grade));
        }
    }
}
}
