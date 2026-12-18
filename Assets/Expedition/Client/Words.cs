using System.Collections.Generic;
namespace Songfeng
{
internal static class Words
{
    static readonly Dictionary<string,string[]> Cards = new Dictionary<string,string[]>
    {
        {"TP01",new[]{"Cadence","Attack speed +16%"}},
        {"TP02",new[]{"Hone","Damage +16%"}},
        {"TP03",new[]{"Lookout","Range +10%"}},
        {"TP04",new[]{"Insight","Crit +12 points"}},
        {"TP05",new[]{"Break","Above half HP +24% damage"}},
        {"TP06",new[]{"Sweep","At or below half HP +28% damage"}},
        {"TP07",new[]{"Initiative","Attack speed +25% for the first 12s"}},
        {"TP08",new[]{"Endure","After 8s damage +22%"}},
        {"TP09",new[]{"Outpost","Before halfway +22% damage"}},
        {"TP10",new[]{"Rearguard","After halfway +28% damage"}},
        {"TP11",new[]{"Pierce","Ignore 8 positive armor"}},
        {"TP12",new[]{"Keen","First 3 attacks +35% damage"}},
        {"TP13",new[]{"Breeze","Range +6%, attack speed +8%"}},
        {"TP14",new[]{"Focus","Lock 1s for +26% damage"}},
        {"TP15",new[]{"Warmup","Attack speed +4% per 3 attacks, max +20%"}},
        {"TP16",new[]{"Horizon","Damage +22% in outer two rings, +8% elsewhere"}},
        {"TN01",new[]{"Delay","Attack speed -10%"}},
        {"TN02",new[]{"Weakness","Damage -12%"}},
        {"TN03",new[]{"Mist","Range -8%"}},
        {"TN04",new[]{"Sluggish","Attack speed -16% for the first 10s"}},
        {"TN05",new[]{"Fatigue","After 8s damage -14%"}},
        {"TN06",new[]{"Blur","Above half HP damage -16%"}},
        {"TN07",new[]{"Doubt","At or below half HP damage -16%"}},
        {"TN08",new[]{"Headwind","Before halfway damage -15%"}},
        {"TN09",new[]{"Dusk","After halfway damage -16%"}},
        {"TN10",new[]{"Rust","First 3 attacks damage -20%"}},
        {"TN11",new[]{"Chill","Attack speed -6%, damage -5%"}},
        {"TN12",new[]{"Haze","Range -5%, damage -5%"}},
        {"TN13",new[]{"Overheat","Attack speed -3% per 4 attacks, max -12%"}},
        {"TN14",new[]{"Shake","First shot on lock -18%"}},
        {"TN15",new[]{"Dust","Lock 1.5s for -14% damage"}},
        {"TN16",new[]{"Frost","Attack speed -14% in outer two rings, -5% elsewhere"}},
        {"MP01",new[]{"Surge","Speed +12%"}},
        {"MP02",new[]{"Sturdy","Max HP +14%"}},
        {"MP03",new[]{"Armor","Armor +6"}},
        {"MP04",new[]{"Barrier","Spawn with 10% shield"}},
        {"MP05",new[]{"Regroup","Restore 8% of max HP the first time HP drops to half"}},
        {"MP06",new[]{"Guard","Above half HP take -12%"}},
        {"MP07",new[]{"Resolve","At or below half HP take -15%"}},
        {"MP08",new[]{"Sprint","First 4s speed +18%"}},
        {"MP09",new[]{"Finish","From 70% progress speed +20%"}},
        {"MP10",new[]{"Pack","Take -10% within 1.5 of an ally"}},
        {"MP11",new[]{"Shell","First 3 hits take -20%"}},
        {"MP12",new[]{"Stride","Speed +3% per 3 cells, max +12%"}},
        {"MP13",new[]{"Brace","First 4s take -15%"}},
        {"MP14",new[]{"Revive","After 6s, heal 1% of max HP per second, up to 6 times"}},
        {"MP15",new[]{"Light","Speed +7%, HP +5%"}},
        {"MP16",new[]{"Bulwark","Armor +3, shield 5%"}},
        {"MN01",new[]{"Mud","Speed -14%"}},
        {"MN02",new[]{"Frail","Max HP -14%"}},
        {"MN03",new[]{"Brittle","Armor -8"}},
        {"MN04",new[]{"Exposed","Take +15%"}},
        {"MN05",new[]{"Chaos","Above half HP take +22%"}},
        {"MN06",new[]{"Spent","At or below half HP speed -22%"}},
        {"MN07",new[]{"Fear","First 4s speed -24%"}},
        {"MN08",new[]{"Stagger","From 70% progress speed -24%"}},
        {"MN09",new[]{"Crowded","Take +18% within 1.5 of an ally"}},
        {"MN10",new[]{"Off guard","First 3 hits take +30%"}},
        {"MN11",new[]{"Long road","Speed -4% per 3 cells, max -16%"}},
        {"MN12",new[]{"Panic","First 4s take +25%"}},
        {"MN13",new[]{"Loose","After 5s take +22%"}},
        {"MN14",new[]{"Floating","Speed -7%, HP -8%"}},
        {"MN15",new[]{"Gap","Armor -4, take +8%"}},
        {"MN16",new[]{"Collapse","Take +30% damage for 3s the first time HP drops to half"}},
        {"T01",new[]{"Road builder","Stage gold +20"}},
        {"T02",new[]{"Ranger","Max life +4"}},
        {"T06",new[]{"Loner","Tower damage +18%"}},
        {"F01",new[]{"Swift","Speed +15%"}},
        {"F02",new[]{"Rush","After half HP speed +28%"}},
        {"F03",new[]{"Leap","Every 6s speed +45% for 1s"}},
        {"F04",new[]{"Plate","Armor +12"}},
        {"F05",new[]{"Shield","Spawn with 20% shield"}},
        {"F06",new[]{"Tough","Slowing effects are halved"}},
        {"F07",new[]{"Regen","Heal 4% every 4s, max 4"}},
        {"F08",new[]{"Shell","At half HP gain 15% shield"}},
        {"F09",new[]{"Drain","Nearby native deaths heal 2%, max 10%"}},
        {"F10",new[]{"Inspire","Nearby common units speed +10%"}},
        {"F11",new[]{"Guard","Nearby common units take -12%"}},
        {"F12",new[]{"Call","At half HP call 2 swarm after 1s"}},
        {"F13",new[]{"Split","Death spawns 2 swarm with 80% HP"}},
        {"F14",new[]{"Legacy","Death grants nearby common units +15% speed for 3s"}},
        {"F15",new[]{"Gift","Death heals nearby common units 10%"}},
    };
    public static bool HasEntry(string id)=>Cards.ContainsKey(id);
    public static string Name(string id)=>Cards.TryGetValue(id,out var s)?s[0]:id;
    public static string Effect(string id)=>Cards.TryGetValue(id,out var s)?s[1]:id;
    public static string Tower(string k)=>new[]{"Gatling","Missile","Glue","Tesla","Flame","Mortar"}[System.Array.IndexOf(Catalog.Kinds,k)];
    public static string Role(string k)=>new[]{"Fast, prefers fliers","Homes in on one enemy, even beyond range","Slows one enemy at a time","Instant hit on one enemy. No base chain.","Hits a cone each attack","Delayed area hit outside the blind zone"}[System.Array.IndexOf(Catalog.Kinds,k)];
    public static string Boss(int k)=>new[]{"12% shield. Stops 1s and gains 8% shield at 60% and 30%.","At 70% and 35% HP, flashes for 1s, then summons 3 fliers at the air entrance, 0.5s apart.","At 75% HP calls 4 boars at 0.6s intervals. At 50% gains a 15% shield. At 25% gains 20% speed until exit."}[k-6];
    const string Simple="万与专东两个丰临为习书买乱仅从仓价众优会传伤体侧偿储关养兽内册写军冲冻准减几凭击则别动励势区华单卫却厅历压双发变叠台叶号吗启响唤喷团围图圆场坚垒声壳处备复头夹奋奖宝实宫宽对导将尘尝层属岩币师带应庙废开弃弯弹强归当录径总悬战扩抢护拥择挡挤损换据掷携摇敌数断无旧时显晓暂术机杀条来极构枫标树档桥检横残气汇没泞泽测济浓涩湿溃滞满灯灵点烧烬热牵独狭猎猫环现电疗盖盘着码砺础确碍离种积称稳穷笔筝简类粮紧约级纳纵线练组细终经结绕给绝继绩续缀缓编缘缩网罗胜胶脉脚脱节荐药获营蓝虚蚀蝉补装见观规视触计认让议记许设证词试诗该误说调谱负财败贩贪购贯贴费资赋赌赠跃踪蹒车转轻输边达过运还进远连迟适选递遗邻鉴钟钱铁铃铜银铺锁锐错镜长门闪间阁阔队阳阵阶险随隐雾静韧页顶项顺须顽预领频额风飞驿鸟鸣齐";
    const string Complex="萬與專東兩個豐臨為習書買亂僅從倉價眾優會傳傷體側償儲關養獸內冊寫軍沖凍準減幾憑擊則別動勵勢區華單衛卻廳歷壓雙發變疊臺葉號嗎啟響喚噴團圍圖圓場堅壘聲殼處備復頭夾奮獎寶實宮寬對導將塵嘗層屬巖幣師帶應廟廢開棄彎彈強歸當錄徑總懸戰擴搶護擁擇擋擠損換據擲攜搖敵數斷無舊時顯曉暫術機殺條來極構楓標樹檔橋檢橫殘氣匯沒濘澤測濟濃澀濕潰滯滿燈靈點燒燼熱牽獨狹獵貓環現電療蓋盤著碼礪礎確礙離種積稱穩窮筆箏簡類糧緊約級納縱線練組細終經結繞給絕繼績續綴緩編緣縮網羅勝膠脈腳脫節薦藥獲營藍虛蝕蟬補裝見觀規視觸計認讓議記許設證詞試詩該誤說調譜負財敗販貪購貫貼費資賦賭贈躍蹤蹣車轉輕輸邊達過運還進遠連遲適選遞遺鄰鑒鐘錢鐵鈴銅銀鋪鎖銳錯鏡長門閃間閣闊隊陽陣階險隨隱霧靜韌頁頂項順須頑預領頻額風飛驛鳥鳴齊";
    public static string Traditional(string text)
    {
        if(string.IsNullOrEmpty(text))return text;
        if(TraditionalText.TryRead(text,out string phrase))return phrase;
        char[] result=text.ToCharArray();
        for(int i=0;i<result.Length;i++){int n=Simple.IndexOf(result[i]);if(n>=0)result[i]=Complex[n];}
        return new string(result);
    }
}
}
