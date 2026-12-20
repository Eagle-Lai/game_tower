using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using UnityEngine;
using FTProject.AOT;
namespace Songfeng
{
public sealed partial class ExpeditionView : MonoBehaviour
{
    public GameObject[] models;
    public Shader lineShader;
    readonly Dictionary<string,GameObject> library=new Dictionary<string,GameObject>();
    Camera cam;
    Material ghostInk;
    Transform actors;
    Map terrain;
    IBattleSurface surface;
    float zoom=1;
    Vector3 center;
    readonly Color mint=new Color(.42f,1,.82f,.85f),fire=new Color(1,.44f,.13f),ice=new Color(.51f,.86f,1);
    readonly Dictionary<int,BattleActor> figures=new Dictionary<int,BattleActor>();
    readonly List<int> retire=new List<int>();
    readonly BattleActorPool pool=new BattleActorPool();
    readonly HashSet<Tower> arrivals=new HashSet<Tower>();
    void PrepareCourt()
    {
        if(!scroll||!cam||!lineShader||models==null)throw new Exception("E-ART");
        foreach(var go in models)
        {
            if(!go)throw new Exception("E-MODEL");
            string id=go.name;
            foreach(var prefix in new[]{"B3D_Enemy_","B3D_Tower_"})
                if(id.StartsWith(prefix,StringComparison.Ordinal))id=id.Substring(prefix.Length);
            library.Add(id,go);
        }
        foreach(var unit in book.units)
            if(!library.TryGetValue(unit.model,out var enemy)||enemy.GetComponent<IBattleActor>()?.HasMotion!=true)
                throw new Exception("E-MODEL "+unit.model);
        foreach(var name in book.units.Select(u=>u.model).Concat(Catalog.Kinds.SelectMany(k=>
            Enumerable.Range(1,FTProject.TowerRoster.MaxGrade).Select(g=>book.Stats(k,g).model))))
            if(!library.TryGetValue(name,out var model)||model.GetComponent<IBattleActor>()==null)throw new Exception("E-MODEL "+name);
        ghostInk=new Material(lineShader);ghostInk.color=new Color(.44f,1,.88f,.48f);
        actors=new GameObject("Expedition.Actors").transform;
        actors.SetParent(transform,false);
    }
    void OnDestroy()
    {
        skin?.Release();
        ClearPortraits();
        controls?.Close();
        if(ghostInk)Destroy(ghostInk);
    }
    Vector3 World(Point p,float h=.045f)=>surface.World((float)p.y,(float)p.x,h);
    int Pick(Vector2 pixel)=>controls.PickCell(pixel);
    bool EditingField => page==6 && game.Editable && !background && !store.Locked && !controls.Confirming;
    bool Planning => EditingField && selected==0 && (placing!=null || cell>=0);
    int PlacementCell => placing==null ? cell : hover;

    // Transactions replace run.path. Hovering reads a separate probe, shared with the length label.
    List<int> probedRoute, candidate, displayedBoard;
    int probedCell=-1;
    bool rerouted;
    List<int> Candidate(int index)
    {
        if(index<0)return null;
        if(probedCell!=index || probedRoute!=run.path)
        {
            probedCell=index;
            probedRoute=run.path;
            candidate=game.Preview(index);
            rerouted=candidate!=null && !candidate.SequenceEqual(probedRoute);
        }
        return candidate;
    }
    void FrameCourt()
    {
        bool grid=Planning || EditingField && invalid>=0 && Time.unscaledTime<flashUntil;
        if(grid && displayedBoard!=run.path)
        {
            displayedBoard=run.path;
            var blockedCells=hud.blockedCells=new bool[terrain.height*terrain.width];
            for(int i=0;i<blockedCells.Length;i++)blockedCells[i]=terrain.Tile(i)!='.';
            foreach(var tower in run.towers)blockedCells[tower.cell]=true;
        }
        controls.Frame(center,zoom,grid);
    }

    void Terrain(Map m)
    {
        actors.SetParent(transform,false);
        surface=controls.Open(hud,m.height,m.width,m.cells,m.Start,m.End,-1);
        actors.SetParent(surface.Root,false);
        terrain=m;zoom=1;center=Vector3.zero;
    }
    BattleActor Show(int id,string name,Vector3 pos,float size=1)
    {
        var prefab=library[name];
        if(figures.TryGetValue(id,out var f)&&f.Prefab!=prefab){Recycle(id);f=null;}
        if(f==null)figures[id]=f=pool.Rent(prefab,actors,id<0?ghostInk:null);
        f.Place(pos,size);
        return f;
    }
    void PreviewFigure(string kind,Vector3 p)
    {
        var ghost=Show(-1,book.Stats(kind).model,p);
        if(!ghost.Fresh)return;
        ghost.View.PrepareTower((int)FTProject.TowerRoster.FromCode(kind),1);
        ghost.Fresh=false;
    }
    void Recycle(int id)
    {
        controls.Audio.ForgetEnemy(figures[id]);
        figures[id].Release();
        figures.Remove(id);
    }
    static float EnemySize(int type)=>type>=6?1.24f:type==5?1.03f:type==1?.60f:.79f;
    bool FinishingCourt=>pool.HasDeaths&&(page==22||page==29||page==30);
    void Defeat(VisualNotice e)
    {
        // The last step may spawn and kill a unit before the next render frame.
        float size=EnemySize(e.type),height=e.air?.94f:0;
        var f=Show(e.target,book.units[e.type].model,World(e.to,height),size);
        f.Run(Quaternion.Euler(0,90+(float)e.angle*Mathf.Rad2Deg,0),
            (float)e.distance/size,0,false);
        controls.Audio.EnemySound(f,true);
        figures.Remove(e.target);
        pool.Die(f,effectTime,size,height);
    }
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)=>surface.Quad(a,b,c,d,color);
    void Line(Vector3 a,Vector3 b,float width,Color color)
    {
        var dir=Vector3.Cross(cam.transform.forward,b-a).normalized*(width*.5f);
        Quad(a-dir,a+dir,b+dir,b-dir,color);
    }
    void Circle(Vector3 p,float radius,Color color,bool dash=false)=>surface.Circle(p,radius,color,dash);
    double lastEffectTime;
    void RenderCourt()
    {
        if(!actors)return;
        bool field=Field;
        pool.UpdateDeaths(effectTime,!field&&!FinishingCourt||field&&terrain!=game.map);
        bool show=field||FinishingCourt;
        actors.gameObject.SetActive(show);
        controls.Audio.SetState(show&&game.Fighting?FTProject.SoundCue.Battle:FTProject.SoundCue.Prepare,
            background||field&&TimeHeld);
        // 同一渲染帧可能推进零步或多步。只使用已经完成的步数。
        float artDelta=(float)(stepsThisFrame*FTProject.BattleClock.StepSeconds);
        if(!show)
        {
            if(terrain!=null)
            {
                actors.SetParent(transform,false);
                controls.Close();
                surface=null;
                terrain=null;
            }
            ClearBursts();
            arrivals.Clear();
            retire.Clear();foreach(int id in figures.Keys)retire.Add(id);
            foreach(int id in retire)Recycle(id);
            return;
        }
        // Keep the last battlefield behind the result panel just for the landing.
        if(!field)
        {
            hud.interactive=hud.showMenu=hud.showSale=hud.showInfo=false;
            if(figures.ContainsKey(-1))Recycle(-1);
            controls.Frame(center,zoom,false);
            surface.BeginFrame(0);
            surface.Focus(-1,false,false,0,0);
            surface.GroundRoute(null,true);
            surface.EndFrame();
            controls.Refresh();
            return;
        }
        if(terrain!=game.map)Terrain(game.map);
        if(restoreCamera){zoom=restoredZoom;center=restoredCenter;restoreCamera=false;}
        FrameCourt();
        RefreshHud();
        float vfxDelta=(float)Max(0,effectTime-lastEffectTime);
        lastEffectTime=effectTime;
        surface.BeginFrame(vfxDelta);
        bool inspect=selected!=0 && (page==7 || page==8 || EditingField);
        int focus=Planning ? PlacementCell : inspect ? cell : -1;
        var path=Planning ? Candidate(focus) : null;
        surface.GroundRoute(run.path,false);
        surface.GroundRoute(rerouted ? path : null,true);
        // 第二章的首领也走飞行路线。
        if(game.Row.counts[4]>0||run.chapter==2&&game.Row.counts[6]>0)DrawFlightGuide();
        float outerRange=0,innerRange=0;
        if(Planning && placing!=null && focus<0 && !blocked && controls.Contact.valid &&
            !OverHud(controls.Contact.position))
        {
            // A free pointer outside the grid carries only the model, never a valid target or range.
            var ray=cam.ScreenPointToRay(controls.Contact.position);
            if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float distance))
                PreviewFigure(placing,ray.GetPoint(distance));
        }
        if(focus>=0)
        {
            var p=World(terrain.P(focus),.075f);
            var t=game.Find(selected);
            string kind=placing ?? (hud.hoverSlot>=0 ? Catalog.Kinds[hud.hoverSlot] : null);
            if(Planning && kind!=null)
            {
                t=new Tower{kind=kind,p=terrain.P(focus),cell=focus};
                PreviewFigure(kind,p);
            }
            if(t!=null&&(ranges||Planning))
            {
                p.y=.104f;
                float radius=(float)game.Range(t),baseRange=(float)book.Stats(t.kind,t.grade).radiusCells;
                outerRange=radius;
                if(Abs(radius-baseRange)>.01f)Circle(p,baseRange,gold,true);
                if(t.Mode == FTProject.AttackMode.Mortar)
                {
                    float inner=(float)game.Inner(t),baseInner=(float)book.Stats(t.kind,t.grade).inner;
                    innerRange=inner;
                    if(Abs(inner-baseInner)>.01f)Circle(p,baseInner,gold,true);
                }
            }
        }
        surface.Focus(focus,selected!=0,path!=null,outerRange,innerRange);
        if(EditingField && focus<0 && invalid>=0 && Time.unscaledTime<flashUntil)
            surface.Focus(invalid,false,false,0,0);
        foreach(var t in run.towers)
        {
            var p=World(t.p,0);
            surface.Shadow(p+new Vector3(.085f,.023f,-.073f),.62f,.53f,.41f);
            var f=Show(t.id,book.Stats(t.kind,t.grade).model,p);
            if(f.Fresh)
            {
                f.View.PrepareTower((int)t.Mode,t.grade);
                if(arrivals.Contains(t))f.View.Arrive(t.grade>1);
            }
            var aim=new Vector2((float)Cos(t.angle),-(float)Sin(t.angle));
            float flame=t.Mode==FTProject.AttackMode.Flame?(float)Max(0,f.FlameUntil-effectTime):0;
            f.View.Track(aim,t.target!=0||t.beats!=0,f.Fresh,vfxDelta,flame);
            f.Fresh=false;
            if(effects)
            {
                bool breath=flame>0;
                surface.DrawTower(f.View,breath?(float)game.Range(t):0,breath?(float)game.Cone(t)*.5f:0,.22f);
            }
        }
        arrivals.Clear();
        foreach(var m in run.mobs)
        {
            float size=EnemySize(m.type);
            var p=World(m.p,m.air?.94f:0);
            var foot=World(m.p,.031f);
            surface.Shadow(foot+new Vector3(m.air?.18f:.06f,0,-.06f),
                size*(m.air?.31f:.41f),size*(m.air?.24f:.34f),m.air?.29f:.41f);
            var f=Show(m.id,book.units[m.type].model,p,size);
            var turn=Quaternion.Euler(0,90+(float)m.angle*Mathf.Rad2Deg,0);
            bool warning=m.Has("warn",game.Now)||m.type==5&&game.Elite(run.wave).Contains("F03")&&(game.Now-m.born)%6>=5;
            f.Run(turn,(float)m.distance/size,artDelta,m.slow>0,warning);
            if(effects&&m.slow>0)surface.Slime(f.View.Hit.position);
            StatusMarks(m,p,size);
            if(warning||m.type>=5)Circle(foot,size*(warning?.65f:.52f),warning?fire:gold,true);
            var anchor=f.View.Health.position+Vector3.up*.073f;
            surface.Bar(anchor,size*.74f,.067f,(float)(m.hp/m.max),m.type>=5?fire:mint,(float)(m.shield/m.max));
        }
        foreach(var s in run.shots)Projectile(s);
        DrawBursts();
        retire.Clear();foreach(var pair in figures)if(pair.Value.Frame!=Time.frameCount)retire.Add(pair.Key);
        foreach(int id in retire)Recycle(id);
        surface.EndFrame();
    }
}
}
