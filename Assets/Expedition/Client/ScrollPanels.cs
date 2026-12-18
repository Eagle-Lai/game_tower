using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using Newtonsoft.Json;
using UnityEngine;
using FTProject.AOT;
namespace Songfeng
{
public sealed partial class ExpeditionView : MonoBehaviour
{
    static Color Ink(int rgb)=>ModeSkin.Hex(rgb);
    void Txt(float x,float y,float w,float h,string text,int size=21,int rgb=0x49311f,TextAnchor align=TextAnchor.MiddleCenter,bool heavy=false)
        =>skin.Text(new Rect(x,y,w,h),text,size,Ink(rgb),align,heavy);
    void Left(float x,float y,float w,float h,string text,int size=21,int rgb=0x49311f,bool heavy=false)
        =>Txt(x,y,w,h,text,size,rgb,TextAnchor.MiddleLeft,heavy);
    void Tag(Rect r,string text,bool bad=false)
    {
        int col=bad?0xf7d1b9:0xd1e7de;
        skin.Round(r,col,col,10);
        Txt(r.x+4,r.y,r.width-8,r.height,text,18,bad?0x992715:0x065648,TextAnchor.MiddleCenter,true);
    }
    void Stamp(Rect r,int icon,string value)
    {
        skin.Box(r,0xb89246,0x103e39,0x0d3732,10);
        skin.Badge(new Rect(r.x+9,r.center.y-17,34,34),icon);
        Txt(r.x+43,r.y,r.width-51,r.height,value,21,0xffdc89,TextAnchor.MiddleCenter,true);
    }
    bool Chip(Rect r,string text,bool selected=false,bool enabled=true)
    {
        skin.Box(r,0xb88d4e,selected?0x137762:0xffe7b3,selected?0x044a42:0xf1d7a3,14,1);
        Txt(r.x+7,r.y+2,r.width-14,r.height-4,text,21,selected?0xffecb4:enabled?0x754721:0x96785c,TextAnchor.MiddleCenter,true);
        return Hit(r,enabled);
    }
    bool LightButton(Rect r,string text,bool ok=true)
    {
        skin.Control(r,false,ok,true);
        Txt(r.x+13,r.y+3,r.width-26,r.height-6,text,23,ok?0x553217:0xffefc9,TextAnchor.MiddleCenter,true);
        return Hit(r,ok);
    }
    bool Link(Rect r,string text)
    {
        Txt(r.x,r.y,r.width,r.height,text,20,0x006454,TextAnchor.MiddleCenter,true);
        Fill(new Rect(r.x+9,r.yMax-9,r.width-18,2),Ink(0x006454));
        return Hit(r);
    }
    string ChapterName(int n)=>L(new[]{"第一章　初入山林","第二章　幽谷深处","第三章　风暴之巅"}[n-1],
        new[]{"I   Forest Gate","II   Deep Valley","III   Storm Summit"}[n-1]);
    string MapName(Map m)=>L(m.name,stages[int.Parse(m.id.Substring(1))-1]);
    void Chapters(int current)
    {
        for(int n=1;n<=3;n++)
        {
            int x=338+(n-1)*263;
            if(n>1)Fill(new Rect(x-60,207,56,2),Ink(0xc1a071));
            Txt(x,184,203,46,ChapterName(n),20,n==current?0x006454:0x745136,TextAnchor.MiddleCenter,true);
        }
    }
    void Stroke2D(Vector2 a,Vector2 b,float width,Color color)
    {
        var saved=GUI.matrix;
        GUI.matrix=saved*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg),Vector3.one)*Matrix4x4.Translate(-a);
        Fill(new Rect(a.x,a.y-width*.5f,(b-a).magnitude,width),color);
        GUI.matrix=saved;
    }
    void Mountain(float x,float y,float size,int color)
    {
        var v=new Vector2(x,y);
        Vector2 Point(float dx,float dy)=>v+new Vector2(dx,dy)*size;
        Stroke2D(Point(-13,9),Point(-3,-11),2.7f*size,Ink(color));
        Stroke2D(Point(-3,-11),Point(3,1),2.7f*size,Ink(color));
        Stroke2D(Point(1,3),Point(7,-4),2.7f*size,Ink(color));
        Stroke2D(Point(6,-4),Point(13,9),2.7f*size,Ink(color));
        Stroke2D(Point(-14,9),Point(14,9),2.7f*size,Ink(color));
    }
    void DrawAtlasTrail()
    {
        if(Event.current.type!=EventType.Repaint)return;
        Vector2 At(float x,float y)=>new Vector2(x*AtlasScale-offset,y*AtlasHeight/724-29);
        void Curve(Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            var last=a-Vector2.up*18;
            for(int i=0;i<=90;i++)
            {
                float u=i/90f,t=1-u;
                var p=a*(t*t*t)+b*(3*t*t*u)+c*(3*t*u*u)+d*(u*u*u);
                if((p-last).sqrMagnitude<145)continue;
                last=p;
                if(p.x>-5&&p.x<1445)skin.Box(new Rect(p.x-4,p.y-3,8,6),0x795329,0xffefa9,0xffd978,3,1);
            }
        }
        Curve(At(710,401),At(733,356),At(795,390),At(833,343));
        Curve(At(833,343),At(871,296),At(870,278),At(910,241));
        Curve(At(910,241),At(944,200),At(936,164),At(887,132));
        Curve(At(1851,400),At(1820,350),At(1877,263),At(1779,205));
    }
    void LobbyScreen()
    {
        var box=new Rect(71,84,530,625);
        skin.Box(box,0xffda82,0x775633,0x674924,33,3);
        skin.Round(ModeSkin.Inset(box,8),0x0a4d44,0x082b2b,26,.98f);
        Fill(new Rect(205,143,55,2),gold);Fill(new Rect(417,143,55,2),gold);
        Txt(261,122,155,45,L("自 由 人 塔 防","FREEDOM TOWER"),19,0xf1ce86);
        Txt(101,170,470,82,L("松风远征","Songfeng Expedition"),54,0xffedbd);
        skin.Plate(new Rect(112,270,448,170));
        Tag(new Rect(133,287,124,34),run!=null?L("正在远征","In progress"):L("准备出发","Ready"));
        Txt(270,286,270,33,run!=null?DifficultyText(run.difficulty):L("已开放 ","Unlocked ")+DifficultyText(profile.difficulty),19,0x54371d,TextAnchor.MiddleRight);
        var map=run!=null?book.Find(run.map):null;
        string headline=run==null?L("三章山路，自选阵容","Three chapters. Your loadout."):
            L("第 ","Chapter ")+run.chapter+L(" 章 · "," · ")+(run.phase=="route"?Source("route"):map!=null?MapName(map):run.map);
        Txt(126,322,420,47,headline,29);
        Txt(123,368,426,35,run==null?L("每关 10 波　·　波间防御塔效果三选一","10 waves · Choose 1 of 3 tower effects"):
            (run.phase=="route"?"":run.wave+" / 10    ·    ")+Source(run.phase)+L("    ·    已保存","    ·    Saved"),19);
        if(run!=null)
        {
            skin.Round(new Rect(135,410,402,12),0xd2b489,0xd2b489,6);
            if(run.phase!="route")skin.Round(new Rect(135,410,40.2f*run.wave,12),0x1b9e80,0x025749,6);
        }
        else Txt(128,399,417,32,L("最高通关难度 ","Best clear ")+(profile.bestDifficulty>=0?DifficultyText(profile.bestDifficulty):"—"),17,0x80582d);
        if(Btn(112,459,448,66,run!=null?L("继续远征","Resume"):L("开始远征","New expedition"),true,true,27))
        {if(run!=null)Push(26);else RequestNew();return;}
        if(run!=null)
        {
            if(LightButton(new Rect(112,543,448,57),L("开始新远征","New expedition"))){RequestNew();return;}
        }
        else if(Btn(112,543,448,57,profile.practiceOpen?L("指定地图练习","Map practice"):L("指定地图练习 · 通关后开放","Practice · Clear to unlock"),profile.practiceOpen))
        {practiceHistory=false;Root(35);return;}
        if(Chip(new Rect(178,618,95,49),L("战绩","Records")))Root(34);
        if(Chip(new Rect(288,618,95,49),L("研习","Study")))Root(32);
        if(Chip(new Rect(398,618,95,49),L("图鉴","Codex"))){search="";tab=index=0;Root(33);}
        Stamp(new Rect(1150,30,174,51),0,L("精华 ","Essence ")+profile.essence);
        var gear=new Rect(1343,24,65,65);skin.Badge(gear,5);if(Hit(gear))Push(36);
        skin.Box(new Rect(986,679,389,64),0xe5b064,0x14524a,0x073e39);
        Txt(1000,685,360,52,run==null?L("本局从第一章开始","Start in Chapter I"):L("上次保存 ","Saved ")+store.SavedAt,20,0xffedbd);
        if(store.Warning!=null)Panel(620,553,703,89,ErrorText(store.Warning),21);
    }
    void RouteScreen()
    {
        skin.Page(L("选择路线","Choose a route"),L("本局生命  ","HP  ")+run.life+" / "+run.maxLife,DifficultyText(run.difficulty));
        Chapters(run.chapter);
        for(int i=0;i<run.routes.Count;i++)
        {
            var route=run.routes[i];var m=book.Find(route.map);
            int x=149+580*i;
            var box=new Rect(x,241,562,372);
            skin.Plate(box,i==chosenRoute);
            Tag(new Rect(x+23,268,76,34),route.risk?L("险路","Risky"):L("平路","Safe"),route.risk);
            Txt(x+111,255,306,54,StageName(m),30);
            int budget=game.StartingGold(m);
            Stamp(new Rect(x+426,261,113,49),1,budget.ToString());
            float unit=Min(472f/m.width,164f/m.height);
            Mini(m,x+281-m.width*unit*.5f,321+(164-m.height*unit)*.5f,unit);
            Left(x+23,490,162,32,UnitName(5+m.chapter),19,0x49311f,true);
            Txt(x+190,490,350,32,L("精英 · ","Elite · ")+Affix(route.first),18,0x49311f,TextAnchor.MiddleRight);
            Left(x+23,522,516,42,L(m.hint,MapHint(m)),19);
            Txt(x+19,563,523,40,route.risk?L("第 8 波额外精英","Extra elite on wave 8"):
                L("第 5 波常规精英","Elite on wave 5"),19,route.risk?0xa3341f:0x006454);
            if(Hit(box))chosenRoute=i;
        }
        var chosen=run.routes[chosenRoute];var target=book.Find(chosen.map);
        int flying=target.waveNumbers.Sum(w=>w.counts[4])+(target.chapter==2?1:0);
        Left(161,641,847,71,L("地面实线 ","Ground ")+Coord(target.groundStart)+L("  飞行虚线 ","  Air ")+Coord(target.airStart)+" → "+Coord(target.exit)+
            L("    总数 ","   Total ")+(target.waveNumbers.Sum(w=>w.total)+(chosen.risk?1:0))+L("   飞行 ","   Air ")+flying+
            (chosen.risk?"\n"+L("第 8 波  ","Wave 8  ")+Affix(chosen.second):""),18,0x704522);
        if(Btn(1054,650,236,64,L("进入 ","Enter ")+MapName(target),true,true,27))Flow("route",g=>g.Enter(chosen.map));
    }
}
}
