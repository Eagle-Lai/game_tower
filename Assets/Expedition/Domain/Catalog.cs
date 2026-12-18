using FTProject;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using Newtonsoft.Json;

namespace Songfeng
{
public sealed class Card
{
    public string id, label, effect, family, group, display;
    public int unlockEssence;
    public double[] values;
}
public sealed class Level
{
    public string id,tower,name,rule,model;
    public int grade,cost;
    public bool preferAir;
    public double damage,intervalSeconds,radiusCells,special,inner,delay;
}
public sealed class Unit
{
    public string name,model,role,phases;
    public bool air;
    public double baseHP,speed,armor;
    public int gold,leak;
    public double[] thresholds;
}
public sealed class Difficulty { public string name,unlock; public int lifeBonus; public double enemyHP,enemySpeed,essence; }
public sealed class Research { public string name,effect; public int[] price; }
public sealed class Landmark { public int x,y; public string choice,name; }
public sealed class Wave { public int wave,total,clearGold; public int[] counts; public double hpFactor; }
public struct Point
{
    public double x,y;
    public Point(double x,double y){this.x=x;this.y=y;}
    public double Distance(Point b)=>Sqrt((x-b.x)*(x-b.x)+(y-b.y)*(y-b.y));
    public Point Towards(Point b,double length)
    {
        var f=CombatRules.TravelFraction(Distance(b),length);
        return new Point(x+(b.x-x)*f,y+(b.y-y)*f);
    }
    public double Angle(Point b)=>Atan2(b.y-y,b.x-x);
}
public sealed class Map
{
    public string id,name,hint,formation;
    public int chapter,width,height,baseGold,mapHPPercent;
    public int[] groundStart,exit,airStart;
    public string[] cells;
    public Wave[] waveNumbers;
    public int Index(int x,int y)=> x<0||y<0||x>=width||y>=height?-1:y*width+x;
    public int At(Point p)=>Index((int)Floor(p.x+.5),(int)Floor(p.y+.5));
    public Point P(int i)=>new Point(i%width,i/width);
    public int Cell(int[] c)=>Index(c[0]-1,c[1]-1);
    public int Start=>Cell(groundStart);
    public int End=>Cell(exit);
    public int Air=>Cell(airStart);
    public char Tile(int i)=>i>=0&&i<width*height?cells[i/width][i%width]:'#';
    public bool Edge(int i,int n=1)=>Min(Min(i%width,width-1-i%width),Min(i/width,height-1-i/width))<n;
    public IEnumerable<int> Around(int c,bool diagonal=false)
    {
        for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++)
        {
            int i=Index(c%width+x,c/width+y);
            if(i>=0&&i!=c&&(diagonal||x*y==0))yield return i;
        }
    }
    // The occupied origin may always be exited. Preview never mutates a live route.
    public List<int> Path(int from,IEnumerable<Tower> towers=null,int preview=-1)
    {
        var prev=new int[width*height];
        if(towers!=null)foreach(var t in towers)prev[t.cell]=-1;
        if(preview>=0)prev[preview]=-1;
        var q=new Queue<int>();q.Enqueue(from);prev[from]=from+1;
        while(q.Count>0)
        {
            int c=q.Dequeue();
            if(c==End)
            {
                var result=new List<int>{c};
                while(c!=from){c=prev[c]-1;result.Add(c);}
                result.Reverse();return result;
            }
            foreach(int i in Around(c))if(prev[i]==0&&Tile(i)!='#'){prev[i]=c+1;q.Enqueue(i);}
        }
        return null;
    }
}
public sealed partial class Catalog
{
    public string version;
    public Card[] cards;
    public Map[] maps;
    public TowerRule[] towerRules;
    public Unit[] units;
    public Landmark[] points;
    public Difficulty[] difficulty;
    public Research[] research;
    public double[] chapter,spawn;
    public int[] settle;
    public static readonly string[] Talents={"T01","T02","T06"};
    public static readonly string[] Kinds=TowerRoster.AllCodes();
    internal static bool ValidLoadout(List<string> kinds)=>kinds?.Count==3&&kinds.Contains("GA")&&
        kinds.Distinct().Count()==3&&kinds.All(Kinds.Contains);
    internal bool IsModifier(string id,char side)=>Get(id)?.family=="waveModifiers"&&id[0]==side;
    readonly Dictionary<string,Card> byId=new Dictionary<string,Card>();
    readonly Dictionary<string,Map> atlas=new Dictionary<string,Map>();
    public Card Get(string id)=>id!=null&&byId.TryGetValue(id,out var c)?c:null;
    public Map Find(string key)=>key!=null&&atlas.TryGetValue(key,out var m)?m:null;
    public static Catalog Load(string json,string towers,string bullets)
    {
        var b=JsonConvert.DeserializeObject<Catalog>(json);
        void Check(bool ok,string field){ if(!ok)throw new FormatException("E-TABLE "+field); }
        Check(b.maps.Length==30&&b.units.Length==9&&b.points.Length==5+Talents.Length&&b.difficulty.Length==5&&b.research.Length==2,"size");
        Check(!string.IsNullOrWhiteSpace(b.version),"version");
        Check(b.settle.Length==5&&b.spawn.Length==4&&b.chapter.Length==3,"policy.size");
        Check(b.spawn.All(x=>x>0)&&b.chapter.All(x=>x>0),"policy.values");
        Check(b.research.All(x=>x.price!=null&&x.price.All(n=>n>0))&&b.difficulty.All(x=>x.enemySpeed>0&&x.enemyHP>0&&x.essence>0),"progression");
        foreach(var point in b.points)Check(point.x>=0&&point.x<2172&&point.y>=0&&point.y<724,"points."+point.name);
        foreach(var m in b.maps)
        {
            Check(m.width>0&&m.height>0&&m.cells.Length==m.height&&m.cells.All(row=>row.Length==m.width&&row.All(c=>".#SE".Contains(c)))&&m.Tile(m.Start)=='S'&&m.Tile(m.End)=='E'&&m.Air>=0&&m.Path(m.Start)!=null,m.id+".cells");
            Check(m.waveNumbers.Length==10&&m.baseGold>0&&m.mapHPPercent>0,m.id+".budget/waves");
            int n=0;
            foreach(var w in m.waveNumbers)
            {
                ++n;
                Check(w.wave==n&&w.hpFactor>0&&w.counts.Length==7&&w.counts.Sum()==w.total&&w.counts.All(i=>i>=0)&&w.counts[5]==(n==5?1:0)&&w.counts[6]==(n==10?1:0),m.id+".wave"+n);
            }
            Check(!b.atlas.ContainsKey(m.id),"maps."+m.id+".duplicate");b.atlas.Add(m.id,m);
        }
        for(int i=0;i<30;i++)Check(b.Find("L"+(i+1).ToString("00"))?.chapter==1+i/10,"maps."+i);
        b.ReadTowers(towers,bullets);
        foreach(var u in b.units)Check(u.baseHP>0&&u.speed>0&&!string.IsNullOrEmpty(u.model),u.name);
        foreach(var c in b.cards)
        {
            Check(!string.IsNullOrEmpty(c.label)&&c.display=="exp."+c.family+"."+c.id,c.id+".key");
            Check(!b.byId.ContainsKey(c.id),"cards."+c.id+".duplicate");
            if(c.family=="waveModifiers")
            {
                bool composite=" TP13 TP16 TN11 TN12 TN16 MP15 MP16 MN14 MN15 ".Contains(" "+c.id+" ");
                Check(c.values!=null&&c.values.Length==(composite?2:1)&&c.values.All(x=>!double.IsNaN(x)&&!double.IsInfinity(x)),c.id+".values");
            }
            Check(!string.IsNullOrEmpty(c.effect),c.id+".effect");
            b.byId.Add(c.id,c);
        }
        foreach(string id in Talents)Check(b.Get(id)?.family=="talents","cards."+id);
        foreach(string group in new[]{"TP","TN","MP","MN","F"})
        {
            int size=group=="F"?15:16;
            for(int i=1;i<=size;i++)
            {
                string id=group+i.ToString("00");
                Check(b.Get(id)?.family==(group=="F"?"eliteAffixes":"waveModifiers"),"cards."+id);
            }
        }
        Check(b.cards.Length==Talents.Length+15+64,"unknown card");
        return b;
    }
}

public static class Dice
{
    public static int Draw(string key,int limit)
    {
        if(limit<=0)throw new ArgumentException("E-POOL "+key);
        using(var hash=System.Security.Cryptography.SHA256.Create())
        for(int nonce=0;;nonce++)
        {
            var bytes=hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes("1/"+key+"/"+nonce));
            long x=((long)bytes[0]<<24)+(bytes[1]<<16)+(bytes[2]<<8)+bytes[3];
            if(x<(1L<<32)/limit*limit)return (int)(x%limit);
        }
    }
    public static string Side(string seed,int chapter,string map,int wave,string side,string last)
    {
        if(wave<2||wave>10)throw new ArgumentOutOfRangeException();
        string key=seed+"/wave/"+chapter+"/"+map+"/"+wave+"/"+side;
        string group=side+(Draw(key+"/sign",2)==0?"P":"N");
        bool skip=last!=null&&last.StartsWith(group,StringComparison.Ordinal);
        int n=1+Draw(key+"/entry",skip?15:16);
        if(skip&&n>=int.Parse(last.Substring(2)))n++;
        return group+n.ToString("00");
    }
    public static string[] TowerChoices(string seed,int chapter,string map,int wave,string last)
    {
        // 整组只抽一次增减方向，沿用第一张的种子与上波排除规则。
        var choices=new string[3];
        choices[0]=Side(seed,chapter,map,wave,"T",last);
        FillTowerChoices(seed,chapter,map,wave,last,choices,choices[0]);
        return choices;
    }

    internal static void FillTowerChoices(string seed,int chapter,string map,int wave,string last,string[] choices,string anchor)
    {
        string group=anchor.Substring(0,2);
        for(int i=0;i<choices.Length;i++)
        {
            if(choices[i]?.StartsWith(group,StringComparison.Ordinal)==true)continue;
            string key=seed+"/wave/"+chapter+"/"+map+"/"+wave+"/T/"+i;
            var pool=Enumerable.Range(1,16).Select(n=>group+n.ToString("00"))
                .Where(id=>id!=last&&!choices.Contains(id)).ToArray();
            choices[i]=pool[Draw(key+"/entry",pool.Length)];
        }
    }
}
}
