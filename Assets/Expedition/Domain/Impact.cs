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
    double Defense(Mob m,double pen)
    {
        bool high=m.hp>m.max*.5;
        double age=Now-m.born;
        double armor=book.units[m.type].armor+V("MP03")+V("MP16")+V("MN03")+V("MN15")+(F(m,"F04")?12:0);
        double taken=V("MN04")+V("MN15",1)+(high?V("MP06")+V("MN05"):V("MP07"));
        if(age<4)taken+=V("MP13")+V("MN12");
        if(age>=5)taken+=V("MN13");
        if(m.Has("MN16",Now))taken+=V("MN16");
        if(m.hits<3)taken+=V("MP11")+V("MN10");
        if(r.wind=="MP10"||r.wind=="MN09")foreach(var x in r.mobs)
            if(x!=m&&!x.dead&&x.p.Distance(m.p)<=1.5){taken+=V("MP10")+V("MN09");break;}
        if(Aura(m,"F11"))taken-=12;
        armor-=Min(pen,Max(0,armor));
        return (1-Clamp(armor,-20,60)*.01)*Clamp(1+.01*taken,.5,2);
    }
    void Hit(Shot s,Mob m,Tower live)
    {
        var t=s.tower;
        bool high=m.hp>m.max*.5;
        double damage=s.damage;
        damage+=high?V("TP05")+V("TN06"):V("TP06")+V("TN07");
        damage+=m.progress<.5?V("TP09")+V("TN08"):V("TP10")+V("TN09");
        bool critical=s.crit>0&&Roll("crit/"+t.id+"/"+t.beats+"/"+m.id+"/"+m.hits,10000)<Min(75,s.crit)*100;
        double value=book.Stats(t.kind,t.grade).damage*Clamp(1+damage*.01,.4,4)*(critical?1.5:1)*Defense(m,s.penetration);
        m.hits++;
        Hurt(m,value,live,t.kind,t.id,critical);
    }
    void Hurt(Mob m,double value,Tower source,string kind,int sourceId,bool critical)
    {
        if(m.dead)return;
        var hit=new DamageResult(m.hp,value,m.shield);
        var actual=hit.Applied;
        Visual("hit",m,source,actual,critical);
        r.log.damage+=actual;
        r.log.byTower.TryGetValue(kind,out var previousDamage);
        r.log.byTower[kind]=previousDamage+actual;
        m.shield=hit.Shield;m.hp=hit.Remaining;
        if(!hit.Killed)return;
        m.dead=true;
        Visual("defeat",m,source);
        if(m.extra)return;
        if(m.type==5)r.elite=true;
        if(m.type>=6)r.king=true;
        if(F(m,"F13"))for(int i=0;i<2;i++)SpawnAt(1,Now,true,m.p,.8);
        foreach(var x in r.mobs)if(!x.dead&&x.p.Distance(m.p)<=2)
        {
            if(m.type<5&&F(x,"F09")&&x.drain<5){Restore(x,2);x.drain++;}
            if(x.type>=5)continue;
            if(F(m,"F14"))x.Buff("F14",Now+3);
            if(F(m,"F15"))Restore(x,10);
        }
        int gold=book.units[m.type].gold;
        if(gold>0)Visual("gold",m,null,gold);
        Change("KO "+m.id+"/"+sourceId,gold);
    }
}
}
