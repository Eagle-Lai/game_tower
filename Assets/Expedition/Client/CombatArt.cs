using FTProject;
using System;
using static System.Math;
using UnityEngine;
using FTProject.AOT;
namespace Songfeng
{
public sealed partial class ExpeditionView : MonoBehaviour
{
    struct Pulse
    {
        public Vector3 a;
        public double born;
        public float life,width;
        public string type,label;
        public int variant;
        public Color color;
    }
    readonly Pulse[] bursts=new Pulse[100];
    readonly Pulse[] captions=new Pulse[22];
    int burstCursor,captionCursor;
    string battleId;
    int battleWave;
    void ClearBursts()
    {
        Array.Clear(bursts,0,bursts.Length);Array.Clear(captions,0,captions.Length);
        surface?.ClearAttacks();
    }
    void PulseAt(string type,Vector3 a,float life,Color hue,float width)
    {
        int i=burstCursor++%bursts.Length;
        bursts[i]=new Pulse{born=effectTime,type=type,a=a,life=life,color=hue,variant=burstCursor,width=width};
    }
    void Caption(Vector3 p,string value,Color c,bool big=false)
    {
        int i=captionCursor++%captions.Length;
        captions[i]=new Pulse{born=captionTime,a=p,label=value,life=FTProject.AOT.BattleHud.FloatSeconds,color=c,variant=captionCursor,width=big?25:19};
    }
    void ReadCombatEvents()
    {
        if(terrain==null||run!=null&&terrain!=game.map)return;
        // 波末结算会先切换波号，上一波最后几步的表现仍要保留到揭示结束。
        if(game.Fighting&&(battleId!=run.id||battleWave!=run.wave))
        {
            ClearBursts();battleId=run.id;battleWave=run.wave;
        }
        foreach(var e in game.visuals)
        {
            // Defeat is part of the character animation, independent of optional particles.
            if(e.action=="defeat")Defeat(e);
            var floor=World(e.to,.055f);
            var target=World(e.to,e.air?1.36f:e.type>=6?.84f:.42f);
            if(e.target>0&&figures.TryGetValue(e.target,out var targetView)&&targetView.View.Hit)
                target=World(e.to,targetView.View.Hit.position.y);
            var mode=TowerRoster.FromCode(e.kind);
            if(e.action=="cast")
            {
                controls.Audio.Play(BattleSounds.Fire(mode));
                if(figures.TryGetValue(e.actor,out var tower))
                {
                    var delta=target-World(e.from,0);
                    surface.Fire(tower.View,new Vector2(delta.x,delta.z),Max(0,e.beat-1),target,effects);
                    if(mode==AttackMode.Flame) tower.FlameUntil=effectTime+.22;
                }
                continue;
            }
            if(e.action=="impact")
            {
                controls.Audio.Play(BattleSounds.Impact(mode));
                if(effects)surface.Impact(mode,mode==AttackMode.Mortar?floor:target,e.level,(float)e.radius);
                continue;
            }
            if(e.action=="hit"&&figures.TryGetValue(e.target,out var struck))
            {
                if(effects)struck.View.Impact();
                if(e.value>=1)controls.Audio.EnemySound(struck,false);
            }
            if(!effects)continue;
            switch(e.action)
            {
                case "hit":
                    if(e.critical||e.value>=12||e.target%3==0)
                        Caption(target,e.value.ToString("0.#")+(e.critical?"!":""),e.critical?gold:Color.white,e.critical);
                    if(e.critical)PulseAt("spark",target,.18f,gold,.26f);
                    break;
                case "defeat":
                    PulseAt("leaves",target,.45f,e.type>=5?gold:mint,.48f);
                    break;
                case "birth":
                    if(e.type>=5)PulseAt("summon",floor,.62f,e.type>=6?fire:gold,.92f);
                    break;
                case "phase":
                    Caption(target,L("阶段 ","Phase ")+e.value,gold,true);
                    PulseAt("summon",floor,.71f,fire,1.3f);
                    break;
                case "gold":Caption(target+Vector3.up*.43f,"+"+e.value,gold);break;
                case "leak":Caption(target,e.value>0?"−"+e.value+L(" 生命"," HP"):L("抵挡","Blocked"),e.value>0?fire:mint,true);break;
            }
        }
    }
    void CombatLabels()
    {
        if(!effects||(!game.Fighting&&run.phase!="reveal")||Event.current.type!=EventType.Repaint)return;
        foreach(var c in captions)
        {
            float age=(float)(captionTime-c.born);
            if(age>=c.life)continue;
            var p=Logical(cam.WorldToScreenPoint(c.a));
            float f=age/c.life;
            p.y-=29+48*f;p.x+=(c.variant%3-1)*(11+13*f);
            if(p.y<139||p.y>672||p.x<30||p.x>1410)continue;
            var r=new Rect(p.x-78,p.y-16,156,36);
            var col=c.color;col.a=Mathf.Clamp01(3.5f*(1-f));
            Label(r,c.label,(int)c.width,new Color(.05f,.08f,.065f,col.a));r.y-=2;
            Label(r,c.label,(int)c.width,col);
        }
    }
    void Flare(Vector3 p,float size,Color c)
    {
        var u=cam.transform.up*size;var v=cam.transform.right*size;
        Quad(p-u,p+v,p+u,p-v,c);
    }
    void DrawBursts()
    {
        if(!effects||!game.Fighting&&run.phase!="reveal")return;
        for(int i=0;i<bursts.Length;i++)
        {
            var b=bursts[i];
            float age=(float)(effectTime-b.born);
            if(age>=b.life)continue;
            float t=age/b.life;
            Color hue=b.color;hue.a=1-t;
            float scale=b.width;
            switch(b.type)
            {
                case "summon":
                    Circle(b.a,scale*(.19f+.9f*t),hue);
                    Flare(b.a,scale*(1-t)*.39f,hue);
                    goto case "spark";
                case "leaves":case "spark":
                    int nMax=b.type=="leaves"?9:6;
                    for(int k=0;k<nMax;k++)
                    {
                        float angle=2*Mathf.PI*k/nMax+b.variant;
                        var d=new Vector3(Mathf.Sin(angle),.6f+(.3f*(k%3)),Mathf.Cos(angle));
                        var v=b.a+d*scale*t;
                        v.y+=b.life*(1.8f*t-2.4f*t*t);
                        if(b.type=="leaves")Flare(v,.072f*(1-t),hue);
                        else Line(v,v+d*.08f,.034f,hue);
                    }
                    break;
            }
        }
    }
    // Draw faceted light cores in world space. Cull rear faces before the transparent ink pass.
    void Projectile(Shot s)
    {
        // A shot can outlive a sold tower or come from its previous grade.
        IBattleActor source=null;
        if(figures.TryGetValue(s.tower.id,out var figure)&&s.tower.grade==game.Find(s.tower.id)?.grade)
            source=figure.View;
        if(s.tower.Mode==AttackMode.Missile)
        {
            var victim=game.Enemy(s.target);
            float height=victim!=null&&victim.air?1.31f:.56f;
            surface.Missile(source,World(s.tower.p,0),World(s.pos,0),World(s.aim,height),s.tower.grade,effects);
            return;
        }
        var launch=source!=null?source.OutletAt(Max(0,s.tower.beats-1),
            Quaternion.Euler(0,90+(float)s.angle*Mathf.Rad2Deg,0)):World(s.pos,.86f);
        float progress=(float)((game.Now-s.created)/Max(.001,s.due-s.created));
        surface.Shell(launch,World(s.aim,.07f),progress,s.tower.grade,(float)s.radius,effects);
    }
}
}
