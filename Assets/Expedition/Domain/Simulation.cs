using FTProject;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using Newtonsoft.Json;

namespace Songfeng
{
public sealed partial class Game
{
    const double Dt=BattleClock.StepSeconds;
    void PlanWave()
    {
        r.pending.Clear();
        var counts=(int[])Row.counts.Clone();
        int[] order=r.wave==7?new[]{3,0,1,2,4}:new[]{0,1,2,3,4};
        double at=0;
        for(int batch=0;batch<(r.wave==8?2:1);batch++)
        {
            var list=new List<int>();
            var left=counts.Take(5).Select(n=>r.wave==8?(n+1-batch)/2:n).ToArray();
            while(left.Sum()>0)foreach(int kind in order)if(left[kind]>0){list.Add(kind);left[kind]--;}
            if(batch==0&&(counts[5]>0||r.wave==8&&r.risk))list.Insert((list.Count+1)/2,5);
            if(counts[6]>0)list.Insert(4,5+r.chapter);
            if(batch==1)at+=book.spawn[3];
            foreach(int type in list)
            {
                SpawnAt(type,at,false,map.P(book.units[type].air?map.Air:map.Start),type==5&&r.wave==8?.8:1);
                at+=book.spawn[type==1?2:r.wave<=4?0:1];
            }
        }
    }
    void SpawnAt(int type,double at,bool extra,Point p,double health=1)
    {
        if(extra&&r.extraCount>=12)return;
        if(extra){r.extraCount++;Note("+"+type+" @"+at.ToString("F2"));}
        var s=new Spawn{type=type,at=at,p=p,extra=extra,id=++r.next,health=health};
        int i=r.pending.FindIndex(a=>a.at>at);
        if(i<0)r.pending.Add(s);else r.pending.Insert(i,s);
    }
    bool F(Mob m,string id)=>m.type==5&&Array.IndexOf(Elite(r.wave),id)>=0;
    public double Health(int type,bool extra=false,double scale=1)
    {
        var unit=book.units[type];
        double pct=V("MP02")+V("MP15",1)+V("MN02")+V("MN14",1);
        return Max(1,Floor(.5+unit.baseHP*scale*map.mapHPPercent*.01*book.difficulty[r.difficulty].enemyHP*
            (type>=6?1:Row.hpFactor*book.chapter[r.chapter-1])*(1+pct*.01)));
    }
    void Birth(Spawn s)
    {
        Seen("U"+s.type);
        var m=new Mob{type=s.type,id=++r.next,p=s.p,extra=s.extra,born=Now,air=book.units[s.type].air};
        m.max=m.hp=Health(s.type,s.extra,s.health);
        Shield(m,V("MP04")+V("MP16",1)+(F(m,"F05")?20:0)+(m.type==6?12:0));
        RouteMob(m);r.mobs.Add(m);Visual("birth",m);
    }
    static void Shield(Mob m,double percent)=>m.shield=Min(.6*m.max,m.shield+percent*.01*m.max);
    static void Restore(Mob m,double percent)=>m.hp=Min(m.max,m.hp+percent*.01*m.max);
    bool Aura(Mob m,string id)
    {
        if(m.type<5)foreach(var x in r.mobs)if(!x.dead&&F(x,id)&&x.p.Distance(m.p)<=2)return true;
        return false;
    }
    void Move(Mob m)
    {
        double age=Now-m.born;
        double speed=V("MP01")+V("MP15")+V("MN01")+V("MN14");
        if(age<4)speed+=V("MP08")+V("MN07");
        if(m.progress>=.7)speed+=V("MP09")+V("MN08");
        if(m.hp<=m.max*.5)speed+=V("MN06");
        speed+=Min(4,(int)(m.distance/3))*(V("MP12")+V("MN11"));
        if(m.type>=6)speed*=.5;
        if(m.type==8&&m.phase>=3)speed+=20;
        if(F(m,"F01"))speed+=15;
        if(F(m,"F02")&&m.half)speed+=28;
        if(F(m,"F03")&&age>=6&&age%6<1)speed+=45;
        if(Aura(m,"F10"))speed+=10;
        if(m.Has("F14",Now))speed+=15;
        double slow=0;
        foreach(var t in r.towers)if(t.Mode==AttackMode.Glue)
        {
            if(t.target==m.id&&new AttackArea(Range(t)).Contains(m.p.x-t.p.x,m.p.y-t.p.y))slow=Max(slow,t.slow);
        }
        m.slow=Min(m.type>=6?.3:m.type==5?.5:.7,slow*(F(m,"F06")?.5:1));
        if(m.slow>0)r.log.control+=Dt;
        double amount=m.stop>Now?0:book.units[m.type].speed*book.difficulty[r.difficulty].enemySpeed*Clamp(1+speed*.01,.65,1.6)*CombatRules.SlowMultiplier(m.slow)*Dt;
        while(amount>0&&m.step<m.path.Count)
        {
            Point dest=map.P(m.path[m.step]);
            double d=m.p.Distance(dest),part=Min(d,amount);
            if(d>.000001)m.angle=m.p.Angle(dest);
            m.p=m.p.Towards(dest,part);m.distance+=part;amount-=part;
            if(d>part+.0000001)break;
            m.p=dest;
            ++m.step;
        }
        m.arrived=m.step>=m.path.Count;
        m.remaining=m.arrived?0:m.p.Distance(map.P(m.path[m.step]))+m.path.Count-1-m.step;
        m.progress=Max(m.progress,m.distance/Max(.001,m.distance+m.remaining));
    }
    void Threshold(Mob m)
    {
        double age=Now-m.born;
        if(!m.half&&m.hp<=m.max*.5)
        {
            m.half=true;Restore(m,V("MP05"));m.Buff("MN16",Now+3);
            if(F(m,"F08"))Shield(m,15);
            if(F(m,"F12"))for(int i=0;i<2;i++)SpawnAt(1,Now+1,true,m.p);
        }
        if(F(m,"F07")&&m.heals<4&&age>=4*(1+m.heals)){Restore(m,4);m.heals++;}
        if(m.regen<6&&age>=6+m.regen){Restore(m,V("MP14"));m.regen++;}
        if(m.type<6)return;
        var thresholds=book.units[m.type].thresholds;
        while(m.phase<thresholds.Length&&m.hp<=m.max*thresholds[m.phase])
        {
            Note("Boss "+thresholds[m.phase++]);Visual("phase",m,null,m.phase+1);
            if(m.type==6){m.stop=Max(m.stop,Now)+1;Shield(m,8);}
            if(m.type==7)
            {
                m.Buff("warn",Now+1);
                for(int i=0;i<3;i++)SpawnAt(4,Now+1+i*.5,true,map.P(map.Air));
            }
            if(m.type==8&&m.phase==1)for(int i=0;i<4;i++)SpawnAt(2,Now+i*.6,true,map.P(map.Start));
            if(m.type==8&&m.phase==2)Shield(m,15);
        }
    }
    void Leak(Mob m)
    {
        m.dead=true;r.leaks++;if(m.air)r.log.airLeaks++;else r.log.groundLeaks++;
        if(m.type>=6){r.report.bossEscaped=true;r.life=0;Note("Boss → 0");return;}
        int loss=m.extra?1:book.units[m.type].leak;
        string reason="Leak "+m.type+" -"+loss;
        int before=r.life;
        r.life=Max(0,r.life-loss);Note(reason+" HP "+before+"→"+r.life);
        Visual("leak",m,null,before-r.life);
    }
    public bool Step()
    {
        visuals.Clear();
        if(!Fighting)return false;
        int entries=r.log.notes.Count;
        while(r.pending.Count>0&&r.pending[0].at<=Now+1e-8){Birth(r.pending[0]);r.pending.RemoveAt(0);}
        foreach(var m in r.mobs)if(!m.dead)Move(m);
        foreach(var t in r.towers)Fire(t);
        ResolveShots();
        foreach(var m in r.mobs)if(!m.dead)Threshold(m);
        foreach(var m in r.mobs)if(!m.dead&&m.arrived){Leak(m);if(r.life<=0)break;}
        r.mobs.RemoveAll(m=>m.dead);
        ++r.tick;
        if(r.life<=0){Finish("loss");return true;}
        if(r.pending.Count==0&&r.mobs.Count==0){EndWave();return true;}
        return entries!=r.log.notes.Count||r.tick%300==0;
    }
}
}
