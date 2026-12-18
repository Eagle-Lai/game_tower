using FTProject.AOT;
using UnityEngine;
using static FTProject.CourtyardGuard;

namespace FTProject
{
    public sealed partial class CourtyardGuardView
    {
        enum Overlay { None, Menu, Stats, Info, Sale }
        Overlay overlay;
        readonly BattleHud hud = new BattleHud();
        bool rangeVisible;
        readonly int[] counts = new int[BattleHud.TowerCount];

        void BindHud()
        {
            hud.start = StartWave;
            hud.cycleSpeed = () => game.ChangeSpeed();
            hud.menu = OpenMenu;
            hud.pause = CloseOrPause;
            hud.restart = () => AskRewind(game.Wave);
            hud.previous = () => AskRewind(game.Wave - 1);
            hud.primary = () => { if (!game.Locked) Summon(); };
            hud.secondary = () => { Pause(true); overlay = Overlay.Stats; };
            hud.utility = ToggleSound;
            hud.resume = CloseOverlay;
            hud.settings = () => controls.Confirm(L("声音设置", "Sound", "聲音設置"),
                muted ? L("开启本局音效？", "Enable sound effects?", "開啟本局音效？") :
                    L("关闭本局音效？", "Mute sound effects?", "關閉本局音效？"), ToggleSound);
            hud.reset = () => controls.Confirm(L("重新开局", "Restart", "重新開局"),
                L("清空本局塔阵和增益，从第一波重新开始？", "Clear towers and bonuses and restart wave one?", "清空本局塔陣和增益，從第一波重新開始？"), Restart);
            hud.leave = () => controls.Confirm(L("返回首页", "Modes", "返回首頁"),
                L("离开后本局守城进度将丢失。", "Leave and discard this defense run?", "離開後本局守城進度將丟失。"), Home);
            hud.tower = SelectKind;
            hud.build = index => SelectKind(index, false);
            hud.upgrade = MergeSelected;
            hud.sell = () => { if (game.CanRecycle) { Pause(true); overlay = Overlay.Sale; } };
            hud.more = () => { Pause(true); overlay = Overlay.Info; };
            hud.describe = () => Describe(game.Board[selected]);
            hud.back = CloseOverlay;
            hud.toggleRange = () => rangeVisible = !rangeVisible;
            hud.confirmSale = () => { CloseOverlay(); Recycle(selected); selected = -1; };
        }

        void ToggleSound()
        {
            muted = !muted;
            controls.Audio.SetState(null, game.Paused, muted);
        }
        void OpenMenu() { Pause(true); overlay = Overlay.Menu; }
        void CloseOverlay() { overlay = Overlay.None; Pause(false); }
        void CloseOrPause()
        {
            if (overlay != Overlay.None) CloseOverlay();
            else Pause(!game.Paused);
        }

        void AskRewind(int wave)
        {
            if (!game.CanRewind(wave)) return;
            controls.Confirm(wave == game.Wave ? L("重开本波", "Retry wave", "重開本波") :
                L("回退上一波", "Previous wave", "回退上一波"),
                L($"恢复第 {wave+1} 波开战前的塔阵、金币、城防和增益，舍弃此后的进度。",
                    $"Return to the formation, gold, HP and buffs before wave {wave+1}? Later progress will be lost.",
                    $"恢復第 {wave+1} 波開戰前的塔陣、金幣、城防和增益，捨棄此後的進度。"), () =>
            {
                CancelPointer();
                game.Rewind(wave);
                selected = -1;
                overlay = Overlay.None;
                giftDelivered = false;
                revealUntil = 0;
                hitWall = -10;
                controls.Audio.SetState(null, false, muted);
                ClearFeedback();
                controls.ResetWave();
                ReleaseEnemies(reuse: true);
                System.Array.Clear(arrivals, 0, arrivals.Length);
            });
        }

        // Guard purchases stay random. The six classic slots show the deployed
        // counts and let the player select, drag, merge or move an existing tower.
        void SelectKind(int index, bool drag)
        {
            if (game.Locked) return;
            int source = -1;
            for (int n = 1; n <= game.Board.Length; n++)
            {
                int slot = (selected + n) % game.Board.Length;
                var gun = game.Board[slot];
                if (gun != null && gun.Type.Slot() == index) { source = slot; break; }
            }
            if (source < 0)
            {
                Notify(TowerName(TowerRoster.At(index)) + " · " + L("尚未入阵，请随机召唤", "Not deployed. Use Summon.", "尚未入陣，請隨機召喚"));
                return;
            }
            rangeVisible = true;
            if (!drag && selected >= 0 && game.Board[selected] == null)
            {
                Move(source, selected);
                selected = -1;
                return;
            }
            selected = source;
            if (!drag) return;
            var input = BattlePointer.Contact;
            rawPointer = input.position;
            if (input.up)
            {
                if (!controls.OverUI(rawPointer)) Move(source, PickSlot());
                selected = -1;
                return;
            }
            origin = source;
            finger = input.finger;
            pressed = dragging = true;
        }

        void MergeSelected()
        {
            if (!game.Match(selected)) return;
            for (int i = 0; i < game.Board.Length; ++i)
                if (game.Pair(i, selected))
                {
                    CloseOverlay();
                    Move(i, selected);
                    selected = -1;
                    return;
                }
        }

        void Recycle(int slot)
        {
            if (slot < 0 || !game.CanRecycle || game.Locked) return;
            int refund = game.Board[slot].Refund;
            game.Recycle(slot);
            Pop(ToPanel(DefenseLayout.Slot(slot)), "+" + refund, 0xffe487);
            Notify(L("回收获得 ", "Recycled for ", "回收獲得 ") + refund + L(" 金", " gold", " 金"));
            AnnounceGift();
        }

        void RefreshHud()
        {
            var h = hud;
            bool fighting = game.Phase == Stage.Fighting;
            h.finished = game.Finished;
            h.Status(game.Gold, game.Hp, MaxHp, game.Wave + 1, 10, game.Speed, fighting, game.Paused,
                !game.Locked, fighting && game.CanRewind(game.Wave), game.CanRewind(game.Wave - 1));
            h.interactive = !game.Choosing && !game.Finished && overlay == Overlay.None && !controls.Confirming;
            h.startLabel = fighting ? L("已出怪 ", "Out ", "已出怪 ") + game.Spawned + "/" + game.Total :
                game.Phase == Stage.Break ? L("提前开波 ", "Start ", "提前開波 ") + Mathf.CeilToInt(game.Gap) + "s" :
                L("开始", "Start", "開始");
            h.primaryLabel = game.CanRecycle ? L("拖至此处回收", "Drop to recycle", "拖至此處回收") :
                game.Full ? L("合并腾位", "Merge towers", "合併騰位") :
                L("召唤 ", "Summon ", "召喚 ") + Price + L("  ·  赠塔 ", "  ·  Gift ", "  ·  贈塔 ") + (game.Gift ? 5 : game.Paid % 5) + "/5";
            h.secondaryLabel = L("增益", "Buffs", "增益");
            h.utilityLabel = muted ? L("开声音", "Unmute", "開聲音") : L("静音", "Mute", "靜音");
            h.showMenu = overlay == Overlay.Menu;
            h.leaveLabel = L("返回首页", "Modes", "返回首頁");
            System.Array.Clear(counts, 0, counts.Length);
            foreach (var gun in game.Board) if (gun != null) counts[gun.Type.Slot()]++;
            for (int i = 0; i < counts.Length; i++) h.Stock(i, counts[i], !game.Locked);
            var t = selected < 0 ? null : game.Board[selected];
            h.Selection(selected >= 0, t != null, !game.Locked && !dragging,
                selected >= 0 ? DefenseLayout.Slot(selected) : default);
            h.showInfo = t != null && overlay == Overlay.Info;
            h.showSale = t != null && overlay == Overlay.Sale;
            if (t != null)
            {
                h.Tower((int)t.Type, t.Level, TowerName(t.Type), rangeVisible, t.Refund, game.CanRecycle);
                h.canUpgrade = game.Match(selected);
                h.upgradeCost = L("合并", "Merge", "合併");
                h.saleHint = L("确认回收这座塔？", "Recycle this tower?", "確認回收這座塔？");
            }
            controls.Refresh();
        }

        void Describe(Gun t)
        {
            bool glue = t.Type == AttackMode.Glue;
            hud.attributes[0] = L("等级", "Grade", "等級");
            hud.attributes[1] = glue ? L("减速", "Slow", "減速") : L("伤害", "DMG", "傷害");
            hud.attributes[2] = L("射程", "Range", "射程");
            hud.attributes[3] = L("攻击间隔", "Interval", "攻擊間隔");
            hud.attributes[4] = glue ? null : L("秒伤", "DPS", "秒傷");
            void Values(Gun gun, string[] values)
            {
                values[0] = gun.Level.ToString();
                values[1] = glue ? gun.SlowPercent + "%" : game.Attack(gun).ToString("0.#");
                values[2] = game.Range(gun).ToString("0.#");
                values[3] = game.Interval(gun).ToString("0.00") + "s";
                values[4] = (game.Attack(gun) / game.Interval(gun)).ToString("0.#");
            }
            Values(t, hud.current);
            if (hud.hasNext) { var next = t.Copy(); next.Level++; Values(next, hud.next); }
            hud.towerHint = Description(t);
        }
    }
}
