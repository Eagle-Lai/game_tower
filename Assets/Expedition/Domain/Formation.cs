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
    public int Price(string kind)=>book.Stats(kind).cost;
    public int UpgradeCost(Tower t)=>t.grade==TowerRoster.MaxGrade?-1:book.Stats(t.kind,t.grade+1).cost;
    public int RefundPercent(Tower t)=>70;
    public int Refund(Tower t)=>t.paid*RefundPercent(t)/100;
    public List<int> Preview(int cell)=>map.Tile(cell)=='.'&&TowerAt(cell)==null?map.Path(map.Start,r.towers,cell):null;
    public void Build(int cell,string kind)
    {
        Require(Editable&&r.loadout.Contains(kind));
        var path=Preview(cell);Require(path!=null,"E-PATH");
        int price=Price(kind);
        Change(kind+"@"+cell,-price);
        r.towers.Add(new Tower{id=++r.next,cell=cell,kind=kind,p=map.P(cell),paid=price});
        Reroute(path);
    }
    public void Upgrade(int id)
    {
        var t=Find(id);Require(Editable&&t!=null&&t.grade<TowerRoster.MaxGrade);
        int price=UpgradeCost(t);
        Change("↑"+id,-price);
        var wait=Interval(t);
        t.paid+=price;t.grade++;
        if(t.cd>0)t.cd*=Interval(t)/wait;
    }
    public void Sell(int id)
    {
        var t=Find(id);Require(Editable&&t!=null);
        Change("Sell "+id,Refund(t));
        r.towers.Remove(t);Reroute(map.Path(map.Start,r.towers));
    }
    void Reroute(List<int> path)
    {
        r.path=path;
        foreach(var m in r.mobs)if(!m.air)RouteMob(m);
    }
    void RouteMob(Mob m)
    {
        if(m.air){m.path=new List<int>{map.End};m.step=0;return;}
        int cell=map.At(m.p);
        m.path=map.Path(cell,r.towers);
        if(m.path==null)
        {
            // A pocket closed behind the entrance. Walk back through occupied cells until connected.
            var escape=map.Path(cell);m.path=new List<int>();
            foreach(int c in escape)
            {
                var rest=map.Path(c,r.towers);
                if(rest!=null){m.path.AddRange(rest);break;}
                m.path.Add(c);
            }
        }
        m.step=0;
        if(m.path.Count>1&&m.p.Distance(map.P(cell))<.0001)m.step=1;
        m.remaining=m.p.Distance(map.P(m.path[m.step]))+m.path.Count-1-m.step;
    }
    public double Inner(Tower t)=>t.Mode==AttackMode.Mortar?Max(1,book.Stats(t.kind,t.grade).inner):0;
    public double Range(Tower t)
    {
        double radius=book.Stats(t.kind,t.grade).radiusCells;
        double pct=V("TP03")+V("TP13")+V("TN03")+V("TN12");
        return Max(Inner(t)+.5,Clamp(radius*(1+pct*.01),.75*radius,1.5*radius));
    }
    public double Interval(Tower t)
    {
        double p=V("TP01")+V("TP13",1)+V("TN01")+V("TN11")+V("TN16",map.Edge(t.cell,2)?0:1)
            +Min(5,t.beats/3)*V("TP15")+Min(4,t.beats/4)*V("TN13");
        if(Now<12)p+=V("TP07");
        if(Now<10)p+=V("TN04");
        return book.Stats(t.kind,t.grade).intervalSeconds/Clamp(1+p*.01,.6,2.5);
    }
}
}
