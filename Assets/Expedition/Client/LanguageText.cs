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
    static readonly string[] fieldHints={
        "Cover the centre against fliers. Divert ground units to either side.",
        "Use area attacks on both horizontal turns.",
        "The vertical route is short. Lead ground units around the side.",
        "The entrance is reversed. Keep the exit open.",
        "Place short-range towers on the bends.",
        "Cover the middle of the long diagonal.",
        "Lead the wave south along the north edge.",
        "Cover the diagonal flight path and divert ground units outside.",
        "Catch the swarm twice with the same towers.",
        "The gates are offset. Place long-range towers in the centre.",
        "Cover the short flight path on the left.",
        "The wave starts in the south. Send it north.",
        "Guard the exit on the right with single-target towers.",
        "Aim cones at both ends of the central barrier.",
        "Choose one side of the vertical divider.",
        "Leave room below the rocks at both ends.",
        "Fliers cross the central obstacle directly.",
        "Route around the short central rock. Cover the separate flight path at top left.",
        "Cover the inner bends by the three western rocks.",
        "Use the rock near each gate as an anchor.",
        "The west is blocked. Turn the wave inward.",
        "Choose a flank around the central pillar.",
        "Narrow the two-cell passage through the middle.",
        "Cover the short flight path near the right obstacle.",
        "Keep the edges open around the zigzag rocks.",
        "Cover the centre between the two stone gaps.",
        "Watch the direct flight through the middle between the blocked ends.",
        "The gates are near the top left. Cover fliers on the right.",
        "Ground units use the lower right. Fliers cross diagonally.",
        "Space is tight at the exit. Keep the last bend open."
    };
    string MapHint(Map m)=>int.TryParse(m.id.Substring(1),out var n)&&n>0&&n<=fieldHints.Length?fieldHints[n-1]:"";
    string Source(string key)
    {
        if(string.IsNullOrEmpty(key))return "—";
        switch(key)
        {
            case "elite":case "Elite":return L("精英","Elite");
            case "chapter":case "Chapter":return L("章节结算","Chapter cleared");
            case "route":return L("选路","Choose path");
            case "reveal":case "waveChoice":return L("选择防御塔效果","Choose a tower effect");
            case "ready":case "prepare":return L("布阵","Prepare");
            case "fight":case "step":return L("战斗中","In combat");
            case "upgrade":return L("升级","Upgrade");
            case "abandon":return L("放弃","Abandoned");
            case "win":return L("胜利","Victory");
            case "loss":return L("失守","Defeat");
            case "version":return L("版本结清","Version settlement");
            case "KO":return L("击杀","Kill");
            case "Boss":return L("首领","Boss");
            case "Leak":return L("漏怪","Leak");
            case "Start":case "start":case "draft":return L("开局","Start");
            case "sell":case "Sell":return L("出售","Sell");
            case "Clear":return L("守住本波","Wave cleared");
            case "save":case "snapshot":return L("保存","Save");
            case "build":return L("建塔","Build");
            case "study":return L("研习","Study");
            case "reset":return L("重置","Reset");
            case "enter":return L("进入地图","Enter map");
            case "begin":return L("开波","Start wave");
            case "tick":return L("战斗现场","Battle state");
            case "retire":return L("旧版本结算","Settle old run");
            case "suspend":return L("保留现场","Save progress");
            case "replay":return L("同种子练习","Replay seed");
        }
        return book!=null?Title(key):key;
    }
    string ErrorText(string message)
    {
        if(string.IsNullOrWhiteSpace(message))return "";
        string code=message.Split(' ')[0],hint;
        switch(code)
        {
            case "E-ART":case "E-MODEL":case "E-GARDEN":case "E-AUDIO":case "E-VIEW":
                hint=L("场景或音画资源载入失败","Could not load the scene or media");break;
            case "E-VERSION":hint=message.Contains("+")?L("旧版远征已结清，精华 ","Old run settled. Essence ")+message.Substring(message.IndexOf('+')):
                L("存档版本不兼容，请使用匹配版本读取","Incompatible save. Open it with the matching release.");break;
            case "E-WRITE":hint=L("写入失败，请检查可用空间和写入权限","Save failed. Check free space and write permissions.");break;
            case "E-ARCHIVE":case "E-PROFILE":case "E-RUN":case "E-MAP":case "E-WAVE":
                hint=L("无法读取远征存档，原文件已保留","Cannot read the expedition save. Original files retained.");break;
            case "E-BACKUP":hint=L("已恢复到备份记录 ","Restored backup ")+message.Substring(code.Length);break;
            case "E-SUMMARY":hint=L("首页摘要更新失败，远征进度已保存","Expedition saved. Could not update the home summary.");break;
            case "E-BALANCE":hint=L("资源不足","Insufficient resources");break;
            case "E-PATH":hint=L("请保留入口到出口的地面通路","Leave a path from entrance to exit.");break;
            case "E-PHASE":hint=L("当前无法执行此操作，请重新选择","This option is no longer available. Choose again.");break;
            case "E-RELEASE":hint=L("资源版本未能保存","Could not save the resource version.");break;
            case "E-SCENE":hint=L("无法切换场景，请重试","Unable to switch scenes. Try again.");break;
            case "E-HASH":case "E-TABLE":case "E-TEXT":case "E-DATA":
                hint=L("远征配置或文本不完整，请使用配套的资源","Incomplete expedition data or text. Use matching resources.");break;
            default:return L("操作未完成，请重试","Action interrupted. Try again.");
        }
        return hint+"  ·  "+code;
    }
    string NoteText(string line)
    {
        var parts=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length<2)return line;
        if(int.TryParse(parts[0],out int tick))parts[0]=(tick/(double)FTProject.BattleClock.TicksPerSecond).ToString("0.00")+"s";
        var tag=parts[1];
        if(tag.Length==2&&tag[0]=='+'&&tag[1]>='0'&&tag[1]<='8')parts[1]=L("增援 ","Summon ")+UnitName(tag[1]-'0');
        else if(tag.Contains("@"))parts[1]=Title(tag.Split('@')[0])+tag.Substring(tag.IndexOf('@'));
        else parts[1]=Source(tag);
        for(int i=2;i<parts.Length;i++)
        {
            string s=parts[i];
            if(tag=="Leak"&&i==2&&int.TryParse(s,out int kind)&&kind>=0&&kind<9)parts[i]=UnitName(kind);
            else if(s=="HP")parts[i]=L("生命","HP");
        }
        return string.Join("  ",parts);
    }
    string FormationText(string value)
    {
        if(string.IsNullOrWhiteSpace(value))return L("未布塔","No towers");
        return string.Join("  ",value.Split(' ').Select(s=>s.Length>3&&s[3]=='@'?Title(s.Substring(0,2))+" "+s.Substring(2):s));
    }
}
}
