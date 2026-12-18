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
    [Serializable]
    sealed class ViewState
    {
        public string runId,phase,route,talentId;
        public int difficulty,landmark,selected,cell,speed;
        [JsonProperty("talent")]
        int SavedPoint
        {
            set
            {
                string id="T0"+(value-4);
                if(talentId==null&&Catalog.Talents.Contains(id))talentId=id;
            }
        }
        public int[] pages;
        public bool displaySaved,ground,air,ranges,keyboard;
        public float readingY;
        public Dictionary<int,int> focused;
        public float offset,zoom,x,z;
        public List<string> towers;
    }
    // 只保存当前阶段仍可恢复的页面与焦点，防止旧弹窗遮挡新的波间选择。
    static bool CanResumeOverlay(int root,int overlay)
    {
        if(overlay==36||overlay==27||overlay==24)return true;
        return root==6&&(overlay==7||overlay==8||overlay==11||overlay==42||overlay==55);
    }
    void CleanSavedView()
    {
        if(string.IsNullOrEmpty(profile.viewState))return;
        string json=profile.viewState;
        profile.viewState=null;
        if(run==null)return;
        try
        {
            var s=JsonConvert.DeserializeObject<ViewState>(json);
            if(s?.pages==null||s.pages.Length==0||s.runId!=run.id||s.phase!=run.phase)return;
            int root=s.pages[0];
            bool preparing=run.phase=="route"&&run.chapter==1&&(root==3||root==4);
            if(!preparing&&root!=(run.phase=="route"?5:run.phase=="chapter"?22:6))return;
            s.pages=s.pages.Take(1).Concat(s.pages.Skip(1).TakeWhile(id=>CanResumeOverlay(root,id))).ToArray();
            if(s.focused!=null)s.focused=s.focused.Where(pair=>s.pages.Contains(pair.Key)).ToDictionary(p=>p.Key,p=>p.Value);
            if(!preparing){s.towers=run.loadout;s.talentId=run.talent;}
            else if(!Catalog.Talents.Contains(s.talentId)||!profile.unlocked.Contains(s.talentId))s.talentId=null;
            if(s.landmark>=5)s.landmark=5+Max(0,Array.IndexOf(Catalog.Talents,s.talentId));
            profile.viewState=JsonConvert.SerializeObject(s);
        }
        catch(JsonException){ /* 无效的界面缓存不影响对局。 */ }
    }
    ViewState Snapshot()=>new ViewState{
        difficulty=difficulty,talentId=stack[0]==3||stack[0]==4?Talent:run?.talent,landmark=landmark,offset=offset,
        towers=stack[0]==3||stack[0]==4?choices:run?.loadout,
        runId=run?.id,phase=run?.phase,route=run?.routes.ElementAtOrDefault(chosenRoute)?.map,
        pages=stack.ToArray(),speed=battleClock.Speed,selected=selected,cell=cell,
        displaySaved=true,ground=ground,air=air,ranges=ranges,readingY=reading.y,
        keyboard=keyboard,focused=focused.Where(pair=>stack.Contains(pair.Key)).ToDictionary(p=>p.Key,p=>p.Value),
        zoom=zoom,x=center.x,z=center.z};
    void SaveDraft()
    {
        if(store!=main||practiceMap!=null||page!=3&&page!=4||run!=null)return;
        PlayerPrefs.SetString(ModePort.Key+"draft",JsonConvert.SerializeObject(Snapshot()));
        PlayerPrefs.Save();
    }
    bool LoadChoices(ViewState state)
    {
        if(state==null)return false;
        int savedTalent=5+Array.IndexOf(Catalog.Talents,state.talentId);
        if(state.difficulty<0||state.difficulty>profile.difficulty||
            state.towers==null||
            !state.towers.Contains("GA")||state.towers.Count>3||!state.towers.All(Catalog.Kinds.Contains)||
            state.towers.Distinct().Count()!=state.towers.Count)return false;
        talent=savedTalent>=5&&OpenPoint(savedTalent)?savedTalent:5;
        difficulty=state.difficulty;landmark=state.landmark>=5?talent:Mathf.Clamp(state.landmark,0,4);
        choices.Clear();choices.AddRange(state.towers);
        tracking=false;offset=Mathf.Clamp(state.offset,0,AtlasLimit);
        return true;
    }
    bool ResumeDraft()
    {
        try
        {
            var s=JsonConvert.DeserializeObject<ViewState>(PlayerPrefs.GetString(ModePort.Key+"draft",""));
            if(s?.pages==null||s.pages.Length==0||s.pages[0]!=3&&s.pages[0]!=4||!LoadChoices(s))return false;
            Root(s.pages[0]==4?4:3);return true;
        }
        catch{return false;}
    }
    string Capture()
    {
        if(run==null||store!=main||stack[0]!=3&&stack[0]!=4&&stack[0]!=5&&stack[0]!=6&&stack[0]!=22)return null;
        return JsonConvert.SerializeObject(Snapshot());
    }
    void ResumeRun()
    {
        battleClock.Reset();
        Bind(true);
        if(string.IsNullOrEmpty(game.profile.viewState))return;
        try
        {
            var s=JsonConvert.DeserializeObject<ViewState>(game.profile.viewState);
            if(s.runId!=run.id||s.phase!=run.phase||s.pages.Length==0)return;
            if(s.displaySaved)
            {
                ground=s.ground;air=s.air;ranges=s.ranges;
                focused.Clear();
                if(s.focused!=null)foreach(var pair in s.focused)focused[pair.Key]=Max(0,pair.Value);
                keyboard=s.keyboard;
            }
            chosenRoute=Max(0,run.routes.FindIndex(x=>x.map==s.route));
            if(run.phase=="route"&&run.chapter==1&&(s.pages[0]==3||s.pages[0]==4)&&LoadChoices(s))
            {Root(s.pages[0]);return;}
            if(stack[0]!=s.pages[0])return;
            battleClock.Reset(s.speed);
            if(stack[0]==6)
            {
                restoreCamera=true;restoredZoom=s.zoom;restoredCenter=new Vector3(s.x,0,s.z);
                if(s.selected>0&&game.Find(s.selected)?.cell==s.cell){selected=s.selected;cell=s.cell;}
                else if(s.cell>=0&&game.Editable&&game.Preview(s.cell)!=null)cell=s.cell;
            }
            if(game.Fighting)
            {
                // Preserve the source of a pending sale. Continue returns to the exact tower layer.
                if((s.pages.Contains(7)||s.pages.Contains(8))&&game.Find(selected)!=null)
                {
                    if(page==24)Pop();
                    if(s.pages.Contains(7))Push(7);
                    if(s.pages.Contains(8))Push(8);
                    Push(24);
                }
                else
                {
                    if(page!=24)Push(24);
                    if(s.pages.Contains(55))Push(55);
                }
                if(s.pages.Contains(36))Push(36);
                else if(s.pages.Contains(11))OpenReading(11);
                if(page==11)reading.y=Max(0,s.readingY);
                return;
            }
            foreach(int overlay in s.pages.Skip(1))
            {
                if(!CanResumeOverlay(stack[0],overlay))return;
                if((overlay==7||overlay==8)&&(selected<=0||game.Find(selected)==null))return;
                Push(overlay);
            }
            if(page==11)reading.y=Max(0,s.readingY);
        }
        catch{Bind(true);}
    }
    bool restoreCamera;
    Vector3 restoredCenter;
    float restoredZoom;
}
}
