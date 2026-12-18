using UnityEngine;
using FTProject.AOT;
using ButtonStyle = FTProject.AOT.ModeSkin.ButtonStyle;
using static FTProject.CourtyardGuard;

namespace FTProject
{
    public sealed partial class CourtyardGuardView
    {
        const int Cream = 0xfff4d2, Gold = 0xffdf86, Ink = 0x103e38, Brown = 0x85522d, Rust = 0xa83819;
        static readonly Rect ScreenRect = new Rect(0, 0, 1280, 720);
        // Visible contours in the 512px TacticalForge portraits, ordered by kind and grade.
        static readonly Rect[] TowerCrop = {
            new Rect(93,99,325,396), new Rect(41,51,430,443), new Rect(82,17,350,477),
            new Rect(80,97,352,399), new Rect(65,52,385,443), new Rect(92,17,328,478),
            new Rect(112,98,287,398), new Rect(80,51,354,444), new Rect(100,16,310,480),
            new Rect(122,96,271,400), new Rect(84,51,343,445), new Rect(89,15,332,482),
            new Rect(92,97,329,398), new Rect(67,50,377,445), new Rect(86,16,338,481),
            new Rect(71,98,369,396), new Rect(37,55,440,439), new Rect(76,17,362,479)
        };
        static readonly Rect[] EnemyCrop = {
            new Rect(24,100,464,312), new Rect(22,109,466,295), new Rect(23,78,466,355), new Rect(87,21,338,465)
        };

        void Text(float x, float y, float w, float h, string text, int size, int color)
        {
            skin.Text(Center(new Vector2(x, y), w, h), text, size, ModeSkin.Hex(color), TextAnchor.MiddleCenter, true);
        }
        void Badge(int index, float x, float y, float size) =>
            skin.Badge(Center(new Vector2(x, y), size, size), index);
        void Stars(float x, float y, int count, float size)
        {
            for (int i = 0; i < count; i++) Badge(0, x + (i - (count-1)*.5f)*size, y, size*1.28f);
        }
        static void Sprite(Texture tex, Rect source, float x, float y, float w, float h, bool flip)
        {
            float scale = Mathf.Min(w / source.width, h / source.height);
            var uv = new Rect((flip ? source.xMax : source.x) / 512, 1 - source.yMax / 512,
                (flip ? -source.width : source.width) / 512, source.height / 512);
            GUI.DrawTextureWithTexCoords(Center(new Vector2(x,y), source.width*scale, source.height*scale), tex, uv, true);
        }
        void Portrait(AttackMode type, int level, float x, float y, float w, float h)
        {
            int index = TowerRoster.MaxGrade * type.Slot() + level - 1;
            Sprite(towers[index], TowerCrop[index], x, y, w, h, type != AttackMode.Gatling && type != AttackMode.Tesla);
        }
        void Monster(int type, float x, float y, float w, float h) =>
            Sprite(enemies[type], EnemyCrop[type], x, y, w, h, true);

        // 九宫格绘制纸质面板，保留圆角。
        void Frame(Rect dest)
        {
            skin.Round(new Rect(dest.x+5, dest.y+7, dest.width-10, dest.height-4), 0x241905, 0x271e19, 23, .48f);
            var sheet = skin.Sheet(10);
            var src = new Rect(23,32,1383,1037);
            const float sw = 1430, sh = 1100, s = 304;
            float d = Mathf.Min(82, Mathf.Min(dest.width,dest.height)*.45f);
            for (int j = 0; j < 3; j++)
            {
                float sy = j == 0 ? src.y : j == 1 ? src.y+s : src.yMax-s;
                float dy = j == 0 ? dest.y : j == 1 ? dest.y+d : dest.yMax-d;
                float h = j == 1 ? src.height-2*s : s;
                for (int i = 0; i < 3; i++)
                {
                    float sx = i == 0 ? src.x : i == 1 ? src.x+s : src.xMax-s;
                    float dx = i == 0 ? dest.x : i == 1 ? dest.x+d : dest.xMax-d;
                    var uv = new Rect(sx/sw, 1-(sy+h)/sh, (i == 1 ? src.width-2*s : s)/sw, h/sh);
                    var r = new Rect(dx,dy,(i == 1 ? dest.width-2*d : d)+.45f,(j == 1 ? dest.height-2*d : d)+.45f);
                    GUI.DrawTextureWithTexCoords(r, sheet, uv, true);
                }
            }
        }
        void Roof(float x, float y, float w, float h, string title, int size)
        {
            skin.Image(0, new Rect(x-w/2,y,w,h), 102,18,1050,373);
            skin.Text(new Rect(x-w*.267f,y+h*.39f,w*.534f,h*.39f), title, size, ModeSkin.Hex(Cream));
        }
        void Banner(float x, float y, float w, float h, string title)
        {
            skin.Image(4, new Rect(x-w/2,y,w,h), 15,60,1224,342);
            skin.Text(new Rect(x-w*.268f, y+h*.095f, w*.536f, h*.39f), title, 29, ModeSkin.Hex(Cream));
        }
        void Button(Rect r, string title, ButtonStyle style, int icon = -1, int size = 23)
        {
            skin.ButtonArt(r, style);
            float x = r.center.x;
            if (icon >= 0)
            {
                Badge(icon, x - r.width*.31f, r.center.y, r.height*.64f);
                x += r.width*.065f;
            }
            Text(x,r.center.y-1,r.width*(icon>=0 ? .52f : .72f),r.height*.67f,title,size,style==ButtonStyle.Cream ? Ink : Cream);
        }
        void Divider(float x, float y, float w)
        {
            ModeSkin.Solid(new Rect(x-w/2,y,w,1), ModeSkin.Hex(0xb9823c, 130));
            Spark(new Vector2(x,y), 5, ModeSkin.Hex(0xc48f42));
        }
        void Toast(string text, float y = 568)
        {
            float w = Mathf.Clamp(skin.Style(20).CalcSize(new GUIContent(text)).x + 80, 276, 728);
            var r = Center(new Vector2(780,y),w,43);
            skin.Box(r,0xf9d576,0x154238,0x072f2b,22);
            Spark(new Vector2(r.x+22,y), 5, ModeSkin.Hex(Gold));
            Spark(new Vector2(r.xMax-22,y), 5, ModeSkin.Hex(Gold));
            Text(780,y,w-58,37,text,20,Cream);
        }
        void Deploy()
        {
            Frame(new Rect(391,181,792,360));
            Roof(787,130,421,128,L("布阵迎敌", "Deploy", "佈陣迎敵"),31);
            for (int i = 0; i < TowerRoster.Count; i++)
            {
                float x = 499 + i*115;
                Oval(x,363,87,16,0x472300,60);
                Portrait(TowerRoster.At(i),1,x,316,98,102);
                Text(x,397,111,34,TowerName(TowerRoster.At(i)),21,Ink);
                Text(x,426,111,30,Trait(TowerRoster.At(i)),17,Brown);
            }
            Divider(787,454,653);
            Text(787,489,682,58,L("每次消耗 50 金币随机召唤一座塔，每召唤 5 次赠送一座。",
                "Summon a random tower for 50 gold. Every 5 summons grant a free tower.",
                "每次消耗 50 金幣隨機召喚一座塔，每召喚 5 次贈送一座。"),19,Ink);
        }
        void Reveal()
        {
            float grow = Mathf.Clamp01((1.35f - revealUntil + uiTime) * 4);
            Glow(774,333,421,0xfff9ac,225);
            Flecks(774,325,176,141,35);
            skin.Image(1, new Rect(634,393,280,92),639,852,580,189);
            float h = 220*(.86f+.14f*grow);
            Portrait(revealed,1,774,440-h/2,235,h);
            Banner(774,142,480,123,L("召唤成功","Summoned","召喚成功"));
            skin.Box(new Rect(664,476,220,33),0xf6ca64,0x154b42,0x052f2b,16);
            Text(774,492,210,32,TowerName(revealed)+L("  ·  一级","  ·  Lv. 1","  ·  一級"),20,Cream);
        }
        void MergeGuide(Gun gun)
        {
            Frame(new Rect(442,199,680,312));
            Roof(782,150,386,120,L("合并升级","Merge","合併升級"),30);
            for (int i = 0; i < 3; i++)
            {
                float x = i == 0 ? 544 : i == 1 ? 724 : 985;
                int level = gun.Level + (i == 2 ? 1 : 0);
                if (i == 2)
                {
                    Glow(x,331,199,0xffc844,172);
                    Flecks(x,330,84,68,16);
                }
                Portrait(gun.Type,level,x,327,112,106);
                Stars(x,402,level,18);
            }
            Text(634,331,62,71,"+",46,Brown);
            skin.Image(4,new Rect(813,304,70,54),512,826,267,203);
            Text(782,456,565,47,L("同种同级的塔可以合并，最高三级",
                "Merge matching towers of the same level, up to level 3.",
                "同種同級的塔可以合併，最高三級"),21,Ink);
        }
        void Intermission()
        {
            Frame(new Rect(463,183,627,351));
            string cleared = game.Wave.ToString();
            Roof(776,124,434,130,L("第 " + cleared + " 波告捷","Wave " + cleared + " clear","第 " + cleared + " 波告捷"),27);
            skin.Image(4,new Rect(589,253,57,42),78,832,291,211);
            Text(792,273,284,46,L("守波 +","Wave +","守波 +")+WaveGold,27,Rust);
            int kills = game.ClearedKills;
            Text(776,310,514,30,L($"击退 {kills}  ·  击杀 +{kills*KillGold}  ·  总收入 +{game.ClearedIncome}",
                $"{kills} defeats  ·  Kills +{kills*KillGold}  ·  Total +{game.ClearedIncome}",
                $"擊退 {kills}  ·  擊殺 +{kills*KillGold}  ·  總收入 +{game.ClearedIncome}"),17,Brown);
            Divider(776,335,497);
            Text(776,366,470,42,L($"第 {game.Wave+1} 波敌情", $"Wave {game.Wave+1} incoming", $"第 {game.Wave+1} 波敵情"),23,Ink);
            int groups = 0;
            for (int i = 0; i < 4; i++) if (game.Count(i) > 0) groups++;
            int j = 0;
            float pitch = groups == 3 ? 177 : 238;
            for (int i = 0; i < 4; i++)
            {
                if (game.Count(i) == 0) continue;
                float x = 776 + (j++ - (groups-1)*.5f)*pitch;
                Monster(i,x-35,447,93,92);
                Text(x+50,424,77,32,EnemyName(i),19,Brown);
                Text(x+50,461,77,36,"× "+game.Count(i),23,Ink);
            }
        }

        void Guide()
        {
            int focus = Focus;
            Gun gun = focus >= 0 ? game.Board[focus] : null;
            string hint = null;
            if (dragging && gun != null)
            {
                int target = PickSlot();
                if (OverRecycle) hint = L("松开回收", "Release to recycle", "鬆開回收") + "  +" + gun.Refund;
                else if (game.Pair(origin, target)) hint = L("松开合并升级", "Release to merge", "鬆開合併升級");
                else if (target >= 0 && target != origin) hint = game.Board[target] == null ?
                    L("松开移动", "Release to move", "鬆開移動") : L("松开交换", "Release to swap", "鬆開交換");
                else if (Recycling) hint = L("拖至召唤按钮回收", "Drop on Summon to recycle", "拖至召喚按鈕回收");
            }
            else if (notice != null && uiTime < expires) hint = notice;
            else if (focus >= 0 && gun == null) hint = L("点击召唤，或选择已有塔移至此处", "Summon or move a deployed tower here", "點擊召喚，或選擇已有塔移至此處");
            else if (focus >= 0) hint = TowerName(gun.Type) + "  Lv." + gun.Level + "  ·  " + Description(gun);
            else if (game.Phase == Stage.Break) Intermission();
            else if (game.Phase == Stage.Ready)
            {
                // 将准备阶段的教学卡放在右侧，留出实际塔位及其操作区。
                var old = GUI.matrix;
                GUI.matrix = old * Matrix4x4.TRS(new Vector3(305, 90, 0), Quaternion.identity, new Vector3(.75f, .75f, 1));
                try
                {
                    if (game.Paid == 0) Deploy();
                    else if (uiTime < revealUntil) Reveal();
                    else
                    {
                        int i = 0;
                        while (i < game.Board.Length && !game.Match(i)) i++;
                        if (i < game.Board.Length) MergeGuide(game.Board[i]);
                        hint = L("拖动调位，同种同级可合并", "Drag to move or merge matching towers", "拖動調位，同種同級可合併");
                    }
                }
                finally { GUI.matrix = old; }
            }
            else if (uiTime < revealUntil) hint = L("召唤成功 · ", "Summoned · ", "召喚成功 · ") + TowerName(revealed);
            if (hint != null) Toast(hint, 570);
        }

        static readonly int[] BonusIcons = {16,18,21,22,20,17,23};
        string BonusName(Bonus bonus)
        {
            switch (bonus)
            {
                case Bonus.Power: return L("火力强化","Firepower","火力強化");
                case Bonus.Haste: return L("疾速射击","Rapid fire","疾速射擊");
                case Bonus.Range: return L("射程强化","Long reach","射程強化");
                case Bonus.Runner: return L("疾行克星","Runner hunter","疾行剋星");
                case Bonus.Elite: return L("精英克星","Elite hunter","精英剋星");
                case Bonus.Ambush: return L("趁势追击","Ambush","趁勢追擊");
                default: return L("城墙修复","Wall repair","城牆修復");
            }
        }
        void ChoicePanel()
        {
            Gun gun = game.Board[game.LastMerge];
            string name = TowerName(gun.Type);
            Glow(640,173,430,0xffde74,102);
            Flecks(640,164,180,111,46);
            Portrait(gun.Type,gun.Level,640,141,159,169);
            Stars(640,242,gun.Level,30);
            Banner(640,251,592,142,L(name+"升至 "+gun.Level+" 级",name+" · Level "+gun.Level,name+"升至 "+gun.Level+" 級"));
            Text(640,369,540,45,L("选择一项本局增益","Choose one buff for this run","選擇一項本局增益"),24,Cream);
            for (int i = 0; i < 2; i++)
            {
                var bonus = game.Choices[i];
                var r = Choice(i);
                float x = r.center.x;
                Frame(r);
                Badge(BonusIcons[(int)bonus],x-120,498,118);
                Text(x+55,471,248,48,BonusName(bonus),27,Ink);
                Text(x+55,522,249,54,Effect(bonus),19,Rust);
                Button(new Rect(x-141,572,282,61),L("选择","Choose","選擇"), i == 0 ? ButtonStyle.Red : ButtonStyle.Jade, -1,25);
            }
        }
        string StatName(int k)
        {
            switch (k)
            {
                case 0: return L("剩余城防","Wall HP","剩餘城防");
                case 1: return L("波次","Wave","波次");
                case 2: return L("击退","Defeated","擊退");
                default: return L("合并","Merges","合併");
            }
        }
        string StatValue(int k)
        {
            switch (k)
            {
                case 0: return game.Hp+" / "+MaxHp;
                case 1: return (game.Wave+1)+" / 10";
                case 2: return game.Kills.ToString();
                default: return game.Merges+L(" 次",""," 次");
            }
        }
        static readonly int[] StatIcons = {23,17,20,14};
        void PausePanel()
        {
            Frame(new Rect(266,120,748,517));
            Roof(640,61,476,138,L("战斗暂停","Paused","戰鬥暫停"),32);
            for (int i = 1; i <= 3; i++)
            {
                float x = 640 + (i-2)*211;
                Badge(StatIcons[i],x-51,241,63);
                Text(x+30,222,106,29,StatName(i),17,Brown);
                Text(x+30,257,110,35,StatValue(i),22,Ink);
                if (i<3) ModeSkin.Solid(new Rect(x+105,215,1,52),ModeSkin.Hex(0xbf9554,125));
            }
            Divider(640,289,583);
            Text(640,320,476,42,L("本局增益","Current buffs","本局增益"),25,Ink);
            int count = 0;
            for (int i = 0; i < game.Buffs.Length; i++) if (game.Buffs[i] > 0) count++;
            if (count == 0)
                Text(640,425,565,98,L("暂无增益。合并同种同级的塔可选择增益。",
                    "No buffs yet. Merge two identical towers to choose a buff.",
                    "暫無增益。合併同種同級的塔可選擇增益。"),20,Brown);
            int index = 0;
            float spacing = count <= 4 ? 65 : 46;
            for (int i = 0; i < game.Buffs.Length; i++)
            {
                if (game.Buffs[i] <= 0) continue;
                float x = index%2 == 0 ? 493 : 787;
                float y = 437 + (index/2 - ((count+1)/2-1)*.5f)*spacing;
                float h = spacing-5;
                var r = new Rect(x-135,y-h/2,270,h);
                skin.Box(r,0xe2bd87,0xffebc9,0xf5d9ad,12,1);
                Badge(BonusIcons[i],x-106,y,h*.93f);
                Text(x-7,y,146,h-3,BonusName((Bonus)i),18,Ink);
                Text(x+93,y,68,h-3,"× "+game.Buffs[i],18,Rust);
                index++;
            }
            Button(LeaveButton,L("返回首页","Main menu","返回首頁"),ButtonStyle.Cream,10,21);
            Button(RestartButton,L("重新开局","Restart","重新開局"),ButtonStyle.Jade,9,21);
            Button(ContinueButton,L("继续守城","Resume","繼續守城"),ButtonStyle.Red,28,21);
        }

        void Trophy(AttackMode kind, float x, float y, float w, float h)
        {
            skin.Image(1,new Rect(x-w*.59f,y-h*.16f,w*1.18f,h*.32f),639,852,580,189);
            Portrait(kind,3,x,y-h/2,w,h);
        }
        void ResultPanel(bool won)
        {
            if (won)
            {
                Glow(640,276,982,0xffdf73,156);
                Flecks(640,332,559,316,92);
            }
            Frame(new Rect(240,115,800,546));
            Roof(640,50,510,152,won ? L("守城成功","Victory","守城成功") : L("城门失守","Defeat","城門失守"),35);
            if (won)
            {
                Glow(640,269,328,0xffd758,231);
                Trophy(AttackMode.Mortar,510,351,126,133);
                Trophy(AttackMode.Tesla,774,351,135,139);
                Trophy(AttackMode.Gatling,640,365,166,180);
                Flecks(640,278,226,115,37);
            }
            else GUI.DrawTextureWithTexCoords(new Rect(485,190,310,181),skin.Sheet(7),
                new Rect(329f/1983,1-766f/793,1314f/1983,766f/793));
            string foe = EnemyName(game.LastBreach);
            string loss = game.LastBreach == 3 ? L("首领突破了城墙","The boss breached the wall","首領突破了城牆")
                : L(foe+"怪突破了城墙",foe+" enemy breached the wall",foe+"怪突破了城牆");
            Text(640,409,647,43,won ? L("十波来袭，全部守住！","All ten waves held!","十波來襲，全部守住！") : loss,25,won ? Ink : Rust);
            Divider(640,444,633);
            for (int i = 0; i < 4; i++)
            {
                float x = 390 + i*170;
                Badge(StatIcons[i],x-43,484,40);
                Text(x+22,484,95,31,StatName(i),17,Brown);
                Text(x,523,155,42,StatValue(i),22,Ink);
                if (i<3) ModeSkin.Solid(new Rect(x+84,472,1,63),ModeSkin.Hex(0xbd9054,105));
            }
        }
        void Dialog()
        {
            bool won = game.Phase == Stage.Won;
            ModeSkin.Solid(ScreenRect,ModeSkin.Hex(0x031b1a,(byte)(game.Phase == Stage.Lost ? 177 : 148)));
            if (game.Choosing) { ChoicePanel(); return; }
            if (!modelsReady)
            {
                Frame(new Rect(240,147,800,514));
                Text(640,345,592,107,L("塔模型加载失败，请重试或返回首页。","Tower models unavailable. Retry or return to the main menu.",
                    "塔模型載入失敗，請重試或返回首頁。"),24,Ink);
            }
            else if (game.Paused) { PausePanel(); return; }
            else ResultPanel(won);
            Button(HomeButton,L("返回首页","Main menu","返回首頁"),ButtonStyle.Cream,10);
            Button(RetryButton,modelsReady ? L("再来一局","Play again","再來一局") : L("重试","Retry","重試"),ButtonStyle.Red,9);
        }
    }
}
