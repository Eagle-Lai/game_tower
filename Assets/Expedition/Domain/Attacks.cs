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
    public double Cone(Tower t)=>Min(140,book.Stats(t.kind,t.grade).special);
    void Fire(Tower t)
    {
        var mode=t.Mode;
        var stats=book.Stats(t.kind,t.grade);
        double outer=Range(t);
        var area=new AttackArea(outer,Inner(t));
        bool InRange(Mob m)=>!m.dead&&area.Contains(m.p.x-t.p.x,m.p.y-t.p.y);
        var target=Enemy(t.target);
        if(target==null||!InRange(target))
        {
            t.target=0;t.slow=0;t.locked=0;t.changed=true;target=null;
            var scan=new TargetScan();
            foreach(var m in r.mobs)
                if(InRange(m)&&scan.Consider(stats.preferAir&&m.air,m.progress,-m.remaining,m.id))target=m;
            if(target!=null)t.target=target.id;
        }
        else t.locked+=Dt;
        if(target!=null)t.angle=t.p.Angle(target.p);
        bool inFlight=false;
        if(mode.HasFlight()&&t.cd<=Dt+1e-8)
            foreach(var old in r.shots)if(old.tower.id==t.id){inFlight=true;break;}
        if(!CombatRules.Ready(ref t.cd,Dt,target!=null,inFlight))return;
        t.cd+=Interval(t);t.beats++;
        Visual("cast",target,t,mode==AttackMode.Flame?Cone(t):outer);
        if(mode==AttackMode.Glue)t.slow=stats.special*.01;
        else
        {
            var shot=new Shot{tower=t.Copy(),target=target.id,id=++r.next,pos=t.p,aim=target.p,created=Now,due=Now,angle=t.angle,range=outer};
            Snapshot(t,shot,stats);
            r.shots.Add(shot);
        }
        t.changed=false;
    }
    void Snapshot(Tower t,Shot s,Level stats)
    {
        double d=V("TP02")+V("TN02")+V("TN11",1)+V("TN12",1)+V("TP16",map.Edge(t.cell,2)?0:1);
        s.crit=V("TP04");
        s.penetration=V("TP11");
        if(t.changed)d+=V("TN14");
        if(t.beats<=3)d+=V("TP12")+V("TN10");
        if(t.locked>=1)d+=V("TP14");
        if(t.locked>=1.5)d+=V("TN15");
        if(s.created>=8)d+=V("TP08")+V("TN05");
        if(r.talent=="T06")d+=18;
        if(t.Mode==AttackMode.Missile)s.speed=stats.special;
        if(t.Mode==AttackMode.Mortar)
        {
            s.radius=stats.special;
            s.due=s.created+Max(.3,stats.delay);
        }
        s.damage=d;
    }
    void ResolveShots()
    {
        for(int i=0;i<r.shots.Count;)
        {
            var s=r.shots[i];var t=s.tower;var live=Find(t.id);var victim=Enemy(s.target);
            if(s.due>Now+1e-8){i++;continue;}
            if(t.Mode==AttackMode.Missile)
            {
                if(victim==null){r.shots.RemoveAt(i);continue;}
                s.aim=victim.p;
                if(!CombatRules.Chase(ref s.pos.x,ref s.pos.y,s.aim.x,s.aim.y,s.speed*Dt)){i++;continue;}
            }
            r.shots.RemoveAt(i);
            if(t.Mode.HasFlight())
                visuals.Add(new VisualNotice{action="impact",kind=t.kind,to=s.aim,radius=s.radius,level=t.grade,air=victim!=null&&victim.air});
            if(t.Mode==AttackMode.Flame||t.Mode==AttackMode.Mortar)
            {
                bool mortar=t.Mode==AttackMode.Mortar;
                var center=mortar?s.aim:t.p;
                var area=mortar?new AttackArea(s.radius):
                    new AttackArea(s.range,Cos(s.angle),Sin(s.angle),Cos(Cone(t)*PI/360),1,1);
                foreach(var m in r.mobs)
                    if(!m.dead&&area.Contains(m.p.x-center.x,m.p.y-center.y))Hit(s,m,live);
            }
            else if(victim!=null)Hit(s,victim,live);
        }
    }
}
}
