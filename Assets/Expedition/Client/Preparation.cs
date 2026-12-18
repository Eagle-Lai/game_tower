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
    float offset,scrollStart,destination;
    bool tracking;
    Vector2 scrollDown;
    bool scrolling,moved,practiceHistory;
    const float AtlasWidth=3850,AtlasHeight=1032,AtlasScale=AtlasWidth/2172,AtlasLimit=AtlasWidth-1440;
    static readonly string[] places={"Peach Gate","Bridge Pavilion","Hillside Pagoda","Cliff Trail","Cloud Temple","Workshop","Old Pines","Maple Pavilion"};
    static readonly string[] stages={"First Path","Plain","Spine","Returning Wind","Crossing","Diagonal Valley","North Bank","Sunset","Wayside Inn","Slope","West Wall","South Bank","East Wall","Broken Bridge","Screen Ridge","Twin Stones","Stream Rocks","Rock Ring","West Cape","Stone Gate","Cliff Edge","Pillar","Short Ford","East Cape","Scattered Stars","Mountain Pass","Twin Gates","North Bend","South Bend","Return Ridge"};
    Rect AtlasRect=>new Rect(0,0,1440,682);
    bool OpenPoint(int i)=>i<5?profile.difficulty>=i:profile.unlocked.Contains(Catalog.Talents[i-5]);
    void Focus(int i)
    {
        landmark=i;destination=Mathf.Clamp(book.points[i].x*AtlasScale-720,0,AtlasLimit);tracking=true;
    }
    void SelectPoint(int i)
    {
        Focus(i);
        if(!OpenPoint(i))return;
        if(i<5)difficulty=i;else talent=i;
    }
    Vector2 Marker(int i)=>new Vector2(book.points[i].x*AtlasScale-offset,book.points[i].y*AtlasHeight/724-29);
    void ScrollInput()
    {
        Vector2 pixel=Input.mousePosition,p=Logical(pixel);
        if(Input.GetKeyDown(KeyCode.Tab))Focus((landmark+1)%book.points.Length);
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))SelectPoint(landmark);
        float dx=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0);
        float shift=dx*Time.unscaledDeltaTime*650+75*(Input.mouseScrollDelta.x-Input.mouseScrollDelta.y);
        if(shift!=0){tracking=false;offset+=shift;}
        if(tracking)
        {
            offset=Mathf.Lerp(offset,destination,1-Mathf.Exp(-12*Time.unscaledDeltaTime));
            if(Abs(offset-destination)<.35f){offset=destination;tracking=false;}
        }
        if(Input.touchCount>1||Input.touchCount==1&&Input.GetTouch(0).phase==TouchPhase.Canceled)
        {scrolling=false;return;}
        if(Input.GetMouseButtonDown(0)&&AtlasRect.Contains(p)&&p.y>104&&(p.x>80&&p.x<1360||Abs(p.y-350)>43))
        {tracking=false;scrolling=true;moved=false;scrollStart=offset;scrollDown=pixel;}
        if(scrolling)
        {
            if((scrollDown-pixel).magnitude>=7)moved=true;
            if(moved)offset=scrollStart+(scrollDown.x-pixel.x)/Scale;
            if(Input.GetMouseButtonUp(0))
            {
                scrolling=false;
                if(!moved&&AtlasRect.Contains(p))for(int i=0;i<book.points.Length;i++)
                {
                    var v=Marker(i);
                    if(new Rect(v.x-86,v.y-24,172,99).Contains(p)){SelectPoint(i);break;}
                }
            }
        }
        offset=Mathf.Clamp(offset,0,AtlasWidth-1440);
    }
    string DifficultyText(int n)
    {
        var d=book.difficulty[n];
        return L(d.name,new[]{"Trail","Normal","Veteran","Summit","Extreme"}[n]);
    }
    void Atlas()
    {
        Fill(new Rect(0,0,1440,810),Ink(0x21493b));
        GUI.BeginGroup(AtlasRect);
        GUI.DrawTexture(new Rect(-offset,-29,AtlasWidth,AtlasHeight),scroll);
        DrawAtlasTrail();
        for(int i=0;i<book.points.Length;i++)
        {
            var v=Marker(i);if(v.x<-105||v.x>1545)continue;
            bool active=i==difficulty||i==talent,locked=!OpenPoint(i);
            var title=i<5?DifficultyText(i):Title(Catalog.Talents[i-5]);
            float radius=active?46:34;
            skin.Box(new Rect(v.x-radius,v.y-10,radius*2,27),0xffdc8d,active?0xffe66d:0x956b33,active?0xdb8c12:0x604426,17);
            var saved=GUI.matrix;
            GUI.matrix=saved*Matrix4x4.TRS(v,Quaternion.Euler(0,0,45),Vector3.one)*Matrix4x4.Translate(-v);
            skin.Box(new Rect(v.x-10,v.y-10,20,20),0xffed9c,active?0xfff195:locked?0xc0b79d:0x4ea692,active?0xf5a212:locked?0x6a6352:0x0c5e52,4);
            GUI.matrix=saved;
            float w=ModePort.Locale==FTProject.Language.English?182:142;
            var r=new Rect(v.x-w*.5f,v.y+21,w,52);
            skin.Box(ModeSkin.Inset(r,-2),0x684121,0xffde8b,0xc39036,16,2);
            skin.Box(r,0xffdf87,locked?0x585e53:active?0xdf4a1f:0x30765c,locked?0x292d2d:active?0x881708:0x0c362f,15,3);
            if(locked)skin.Badge(new Rect(r.x+9,r.y+9,32,32),3);
            else if(i<5)Mountain(r.x+25,r.y+25,.8f,0xffdf82);
            else IconFor(new Rect(r.x+10,r.y+9,32,32),Catalog.Talents[i-5]);
            Txt(r.x+39,r.y+1,w-48,49,title,26,0xfff0c2,TextAnchor.MiddleCenter,true);
            if(active)skin.Check(new Rect(r.xMax-23,r.y-12,34,34));
        }
        GUI.EndGroup();
        skin.Round(new Rect(156,21,202,47),0x163c37,0x103a32,24,.94f);
        Txt(157,22,200,44,L("↔  左右拖动地图","↔  Drag to explore"),19,0xfff5d9);
        skin.Roof(new Rect(538,3,364,112),L("远征准备","Prepare"),30);
        skin.Box(new Rect(1054,24,359,66),0xffdc83,0x24483e,0x102f29,35,3);
        int n=landmark;
        for(int j=0;j<2;j++)
        {
            bool on=j==0?n<5:n>=5;
            var r=new Rect(1061+j*173,31,171,52);
            if(on)skin.Round(r,0xffebae,0xf3c66a,27);
            Txt(r.x+6,r.y,159,52,(j==0?L("难度  ","")+DifficultyText(difficulty):L("天赋  ","")+Title(Talent)),21,on?0x583919:0xffedbd,TextAnchor.MiddleCenter,true);
            if(Hit(r))Focus(j==0?difficulty:talent);
        }
        if(offset>1&&Btn(20,318,55,64,"‹",true,false,36)){tracking=true;destination=Max(0,offset-630);}
        if(offset<AtlasLimit-1&&Btn(1365,318,55,64,"›",true,false,36)){tracking=true;destination=Min(AtlasLimit,offset+630);}
        skin.Round(new Rect(65,669,1310,6),0x15352a,0x15352a,3,.8f);
        skin.Round(new Rect(65+1310*offset/AtlasWidth,669,1310*1440/AtlasWidth,6),0xffefaf,0xffb13c,3);
        skin.Box(new Rect(28,687,1384,108),0xf0ca77,0x2a5349,0x102c29,24,4);
        bool unlocked=OpenPoint(n),current=n==difficulty||n==talent;
        var key=n<5?null:Catalog.Talents[n-5];
        skin.Box(new Rect(55,708,67,67),0xf0ca77,0x204d3d,0x0b3027,36,3);
        if(n<5)Mountain(88,741,1.45f,0xffdf82);else IconFor(new Rect(65,718,47,47),key);
        Left(144,701,136,34,(n<5?L("难度","Difficulty"):L("天赋","Talent"))+(current?L(" · 已选"," ✓"):unlocked?"":L(" · 未解锁"," · Locked")),18,0xffdf82);
        Left(144,733,138,50,n<5?DifficultyText(n):Title(key),30,0xfff0c1);
        Fill(new Rect(288,710,2,63),Ink(0x967e50));
        string info;
        if(n<5)
        {
            var d=book.difficulty[n];
            info=(n==1?L("标准规则  ","Standard  "):L("敌人生命 ","Enemy HP ")+d.enemyHP+"×  "+L("移速 ","Speed ")+d.enemySpeed+"×  ")+L("生命 ","HP ")+(20+d.lifeBonus)+L("   精华 ×","   Essence ×")+d.essence.ToString("0.##");
        }
        else info=Effect(key);
        Left(315,699,792,46,info,24,0xfff3d3,true);
        string help=unlocked?L(book.points[n].name,places[n])+L("  ·  点选地标更改配置，点击此处回到已选项","  ·  Pick a landmark or tap here to locate selection"):
            n<5?L("通关 ","Clear ")+DifficultyText(n-1):L("研习解锁所需精华 ","Essence to unlock ")+book.Get(key).unlockEssence;
        Left(315,746,794,35,help,18,0xc7e3d3);
        if(Hit(new Rect(52,699,1056,84)))Focus(n<5?difficulty:talent);
        if(Btn(1132,707,255,68,n<5?L("前往天赋  ›","Find talent  ›"):L("选择初始塔  ›","Choose towers  ›"),true,true,26))
        {if(n<5)Focus(talent);else Root(4);}
    }
    void NewDraft()
    {
        choices.Clear();choices.AddRange(new[]{"GA","GL","FL"});talent=5;difficulty=1;offset=0;Root(3);Focus(1);
    }
    void RequestNew()
    {
        if(run!=null)Push(27);else if(!ResumeDraft())NewDraft();
    }
    void Mini(Map m,float x,float y,float size,List<Tower> layout=null)
    {
        var path=m.Path(m.Start,layout)??m.Path(m.Start);
        Vector2 At(int i)=>new Vector2(x+(i%m.width+.5f)*size,y+(i/m.width+.5f)*size);
        for(int i=0;i<m.width*m.height;i++)
        {
            var a=At(i);
            Fill(new Rect(a.x-size/2,a.y-size/2,size+1,size+1),Ink(m.Tile(i)=='#'?0x767760:((i%m.width+i/m.width)%2==0?0xaccc68:0xa6c766)));
        }
        for(int i=1;i<path.Count;i++)
            Stroke2D(At(path[i-1]),At(path[i]),size*.53f,Ink(0xe5ba70));
        var p=At(m.Air);var b=At(m.End);
        int segments=Max(1,Mathf.CeilToInt((p-b).magnitude/8));
        for(int i=0;i<segments;i++)
            Stroke2D(Vector2.Lerp(p,b,(float)i/segments),Vector2.Lerp(p,b,(i+.55f)/segments),1.8f,Ink(0x186696));
        if(layout!=null)foreach(var t in layout)
        {
            var a=At(t.cell);
            IconFor(new Rect(a.x-size*.57f,a.y-size*.75f,size*1.14f,size*1.2f),t.kind);
        }
        foreach(int i in new[]{m.Start,m.End})
        {
            var a=At(i);int c=i==m.Start?0x04765f:0xbd3620;
            var rect=new Rect(a.x-size*.48f,a.y-size*.48f,size*.96f,size*.96f);
            skin.Box(rect,0xffde8a,c,c,size,1);
            Label(rect,i==m.Start?L("起","S"):L("终","E"),15,Color.white);
        }
    }
    static string Coord(int[] v)=>"("+v[0]+", "+v[1]+")";
    string Affix(string[] ids)=>string.Join(" · ",ids.Select(id=>Title(id)));
    string UnitName(int type)=>L(book.units[type].name,new[]{"Walker","Swarm","Boar","Heavy","Flier","Elite","Rock giant","Storm wing","Beast king"}[type]);
    string StageName(Map m)=>m.id+" "+L(m.name,stages[int.Parse(m.id.Substring(1))-1]);
    void StartUI()
    {
        if(page==2){LobbyScreen();return;}
        if(page==3){Atlas();return;}
        if(page==4)
        {
            skin.Page(L("选择初始塔","Choose towers"),L("第二步　 /　 共两步","Step 2 of 2"),Title(Talent));
            Left(150,176,291,49,L("携带 ","Selected ")+choices.Count+L(" / 3 种"," / 3"),28);
            Txt(431,176,584,50,L("加特林固定携带　·　其余五选二","Gatling required  ·  Pick two more"),22,0x79512d);
            if(Link(new Rect(1116,175,174,51),L("恢复推荐","Recommended"))){choices.Clear();choices.AddRange(new[]{"GA","GL","FL"});}
            for(int i=0;i<6;i++)
            {
                string k=Catalog.Kinds[i];bool on=choices.Contains(k);
                if(LoadoutCard(i,k,on))
                {
                    if(k=="GA")continue;
                    if(on)choices.Remove(k);else if(choices.Count<3)choices.Add(k);else Toast(L("先取消一种塔","Remove one tower first"));
                }
            }
            int total=choices.Sum(k=>book.Stats(k).cost);
            int estimate=practiceMap!=null?book.Find(practiceMap).baseGold:run?.routes!=null&&run.routes.Count>0?book.Find(run.routes[0].map).baseGold:book.Find("L01").baseGold;
            estimate+=(Talent=="T01"?20:0)+5*(practiceMap!=null?profile.research:(run?.research??profile.research))[0];
            skin.Box(new Rect(149,580,1142,50),0x86bb93,0x15594f,0x15514a,13);
            Left(166,582,1110,46,L("各建一座需 ","One of each  ")+total+L(" 建造金　 ·　 入场预算 "," gold   ·   Budget ")+estimate+
                (estimate>=total?L("　 可在开局全部建造","   All affordable"):L("　 还差 ","   Short by ")+(total-estimate)),21,0xffedbd);
            if(Btn(1053,650,237,64,practiceMap==null?L("前往选路　›","Select route  ›"):L("开始练习","Practice"),choices.Count==3,true,27))
            {
                if(practiceMap!=null)store=new ExpeditionStore(ModePort.Folder,book,profile);
                Flow("draft",g=>{if(g.r==null)g.Start(difficulty,Talent,choices,practiceMap);else g.Refit(difficulty,Talent,choices);});
            }
            return;
        }
        RouteScreen();
    }
}
}
