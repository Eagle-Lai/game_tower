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
    bool Window(string title,float w=856,float h=508,float centerY=427)
    {
        float x=720-w/2,y=centerY-h/2;
        skin.FullImage(10,new Rect(x,y,w,h));
        skin.Roof(new Rect(540,y-55,360,118),title,30);
        var close=new Rect(x+w-74,y+35,46,46);
        skin.Box(close,0xffde80,0x167365,0x07322b,23,3);
        Txt(close.x,close.y,46,45,"×",32,0xffe499,TextAnchor.MiddleCenter,true);
        if(!Hit(close))return false;
        Back();return true;
    }
    void ResumeDialog()
    {
        if(Window(L("继续远征","Resume"),873,475))return;
        var map=run.phase=="route"?null:book.Find(run.map);
        if(map!=null)
        {
            float side=Min(315f/map.width,173f/map.height);
            Mini(map,514-map.width*.5f*side,357-map.height*.5f*side,side,run.towers);
        }
        else skin.FullImage(8,new Rect(354,272,320,171),ScaleMode.ScaleToFit);
        Left(718,277,364,46,map==null?ChapterName(run.chapter):StageName(map)+"   "+run.wave+"/10",26,0x422812,true);
        Left(718,332,367,45,Source(run.phase),22);
        Left(718,383,368,47,L("生命 ","HP ")+run.life+"/"+run.maxLife+L("     建造金 ","     Gold ")+run.gold,21);
        Left(344,459,762,59,L("保留塔阵和波间选择。战斗中断后以暂停状态恢复。","Your towers and wave choices are saved. Interrupted waves resume paused."),19);
        if(LightButton(new Rect(524,538,142,63),L("返回","Back"))){Back();return;}
        if(Btn(678,536,237,66,L("恢复进度","Resume"),true,true))ResumeRun();
    }
    void PauseDialog()
    {
        if(Window(L("暂停远征","Paused")))return;
        string name=book.Find(run.map)==null?Source(run.phase):MapName(book.Find(run.map));
        Left(343,241,491,51,ChapterName(run.chapter).Split('　',' ')[0]+"  ·  "+name+"    "+run.wave+"/10",28,0x42250c,true);
        Tag(new Rect(851,246,233,39),L("种子 ","Seed ")+run.seed);
        for(int i=0;i<2;i++)
        {
            string id=i==0?game.TowerModifier:game.EnemyModifier;
            Tag(new Rect(432+i*297,306,278,42),id==null?CompactStatus(id,i==0):(i==0?L("我方 ","Us "):L("怪物 ","Foe "))+(id[1]=='P'?"↑ ":"↓ ")+Title(id),Bad(id));
        }
        if(Btn(337,366,766,61,L("设置","Settings")))Push(36);
        if(LightButton(new Rect(337,441,375,61),run.practice?L("结束练习","End practice"):L("保存并退出","Save and leave")))
        {
            Push(57);
            return;
        }
        if(LightButton(new Rect(728,441,375,61),L("放弃本局","Abandon")))Push(27);
        if(!run.practice&&Link(new Rect(805,508,298,47),L("保存并返回首页 ›","Save and return home ›")))Push(50);
        Left(343,507,453,48,run.practice?L("练习不影响正式远征","Practice is separate"):string.IsNullOrEmpty(store.SavedAt)?L("进度将在操作后保存","Saved after each action"):L("已保存 ","Saved ")+store.SavedAt,18);
        if(Btn(601,558,238,68,quickPause?L("返回战场","Back to field"):L("继续","Continue"),true,true,26))
        {
            Back();
            if(page==24)Back();
        }
    }
    void VolumeSlider(string key,float value,float y,string label,int icon)
    {
        skin.Badge(new Rect(337,y,43,43),icon);
        Left(391,y,188,43,label,23);
        var area=new Rect(593,y,366,43);
        var e=Event.current;int id=GUIUtility.GetControlID(FocusType.Passive);
        if(e.type==EventType.MouseDown&&area.Contains(e.mousePosition))GUIUtility.hotControl=id;
        if(GUIUtility.hotControl==id&&(e.type==EventType.MouseDown||e.type==EventType.MouseDrag||e.type==EventType.MouseUp))
        {
            value=Mathf.Clamp01((e.mousePosition.x-area.x)/area.width);
            PlayerPrefs.SetFloat(ModePort.Key+key,value);
            PlayerPrefs.SetInt(ModePort.Key+"pendingAudio",1);
            if(e.type==EventType.MouseUp){GUIUtility.hotControl=0;PlayerPrefs.Save();}
            e.Use();
        }
        skin.Round(new Rect(593,y+17,366,9),0xe3c48c,0xffefcd,5);
        if(value>.001f)skin.Round(new Rect(593,y+17,value*366,9),0x198575,0x04604f,5);
        skin.Box(new Rect(583+value*366,y+11,21,21),0xffdd95,0x168577,0x036657,11);
        Txt(980,y,113,43,Mathf.RoundToInt(value*100)+"%",22,0x533516,TextAnchor.MiddleRight,true);
    }
    void Settings()
    {
        if(Window(L("游戏设置","Settings"),874,590,415))return;
        VolumeSlider("music",ModePort.Music,203,L("音乐","Music"),25);
        VolumeSlider("sfx",ModePort.Sfx,258,L("音效","Sound"),24);
        void Rule(int y)=>Fill(new Rect(339,y,762,1),Ink(0xd7bc89));
        string Toggle(bool on)=>on?L("开启","On"):L("关闭","Off");
        Rule(324);
        Left(339,347,608,53,L("战斗特效","Battle effects"),22);
        if(Chip(new Rect(988,347,113,52),Toggle(effects),effects)){effects=!effects;ClearBursts();ModePort.Pref("fx",effects?1:0);}
        Rule(422);
        Left(339,449,400,65,L("语言","Language"),22);
        for(int i=0;i<3;i++)
        {
            int n=(i+1)%3;
            if(Chip(new Rect(821+i*96,449,86,64),new[]{"EN","简中","繁中"}[n],(int)ModePort.Locale==n))
            {
                ModePort.Pref("lang",n);ModePort.Pref("pendingLang",1);
                if(!Application.isEditor)BootLocalization.Remember((FTProject.Language)n);
            }
        }
        if(Btn(601,595,238,67,L("完成","Done"),true,true,25))Back();
    }
}
}
