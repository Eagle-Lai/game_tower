using FTProject.AOT;
using UnityEngine;
using static FTProject.CourtyardGuard;

namespace FTProject
{
    public sealed partial class CourtyardGuardView
    {
        enum Overlay { None, Menu, Info, Sale }
        Overlay overlay;
        bool saleFromInfo;
        bool MenuOpen => overlay == Overlay.Menu;
        bool TimeHeld => game.Paused || game.Choosing || MenuOpen || controls.Confirming;
        readonly BattleHud hud = new BattleHud();
        bool rangeVisible;
        readonly int[] counts = new int[BattleHud.TowerCount];

        void BindHud()
        {
            hud.start = StartWave;
            hud.cycleSpeed = () => game.ChangeSpeed();
            hud.menu = OpenMenu;
            hud.pause = TogglePause;
            hud.restart = () => AskRewind(game.Wave);
            hud.previous = () => AskRewind(game.Wave - 1);
            hud.primary = () =>
            {
                if (!game.CanEdit) return;
                if (!Moving) Summon();
                else CommitMove();
            };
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
            hud.sell = () => { if (game.CanRecycle) OpenOverlay(Overlay.Sale); };
            hud.more = () => OpenOverlay(Overlay.Info);
            hud.describe = () => Describe(game.Board[selected]);
            hud.back = BackFromTower;
            hud.toggleRange = () => rangeVisible = !rangeVisible;
            hud.confirmSale = () => { CloseOverlay(); Recycle(selected); selected = -1; };
        }

        void ToggleSound() => muted = !muted;
        void OpenMenu() => OpenOverlay(Overlay.Menu);
        void OpenOverlay(Overlay next)
        {
            CancelPointer();
            saleFromInfo = next == Overlay.Sale && overlay == Overlay.Info;
            overlay = next;
        }

        // 弹窗只管理自己的层级。返回详情或确认回收都不能解除玩家的暂停。
        void CloseOverlay() => OpenOverlay(Overlay.None);
        void BackFromTower() => OpenOverlay(saleFromInfo ? Overlay.Info : Overlay.None);
        void TogglePause()
        {
            if (overlay == Overlay.None && game.CanEdit && !controls.Confirming) Pause(!game.Paused);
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
                ClearMove();
                game.Rewind(wave);
                selected = -1;
                overlay = Overlay.None;
                giftDelivered = false;
                revealUntil = 0;
                hitWall = -10;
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
            if (!game.CanEdit || Moving) return;
            int source = -1;
            for (int n = 1; n <= game.Board.Length; n++)
            {
                int slot = (selected + n) % game.Board.Length;
                var gun = game.Board[slot];
                if (gun != null && gun.Type.Slot() == index) { source = slot; break; }
            }
            if (source < 0)
            {
                controls.Audio.Play(SoundCue.UiInvalid);
                Notify(TowerName(TowerRoster.At(index)) + " · " + L("尚未入阵，请随机召唤", "Not deployed. Use Summon.", "尚未入陣，請隨機召喚"));
                return;
            }
            if (!drag && selected >= 0 && game.Board[selected] == null)
            {
                PlanMove(source, selected);
                return;
            }
            if (!drag)
            {
                if (selected != source) rangeVisible = true;
                selected = source;
                notice = null;
                controls.Audio.Play(SoundCue.TowerSelect);
                return;
            }
            var input = BattlePointer.Contact;
            rawPointer = input.position;
            origin = source;
            finger = input.finger;
            pressed = dragging = true;
            if (input.up) { Drop(source); CancelPointer(); }
        }

        void MergeSelected()
        {
            if (!game.CanEdit || !game.Match(selected)) return;
            for (int i = 0; i < game.Board.Length; ++i)
                if (game.Pair(i, selected))
                {
                    PlanMove(i, selected);
                    return;
                }
        }

        void Recycle(int slot)
        {
            if (slot < 0 || !game.CanRecycle || !game.CanEdit) return;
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
            h.interactive = game.CanEdit && overlay == Overlay.None && !controls.Confirming;
            h.startLabel = fighting ? L("已出怪 ", "Out ", "已出怪 ") + game.Spawned + "/" + game.Total :
                game.Phase == Stage.Break ? L("提前开波 ", "Start ", "提前開波 ") + Mathf.CeilToInt(game.Gap) + "s" :
                L("开始", "Start", "開始");
            h.primaryLabel = Moving ?
                L("确认", "Confirm ", "確認") + ActionName(moveFrom, moveTo) :
                game.CanRecycle ? L("拖至此处回收", "Drop to recycle", "拖至此處回收") :
                game.Full ? L("合并提示", "Merge tips", "合併提示") :
                L("召唤 ", "Summon ", "召喚 ") + Price + L("  ·  赠塔 ", "  ·  Gift ", "  ·  贈塔 ") + (game.Gift ? 5 : game.Paid % 5) + "/5";
            h.showMenu = overlay == Overlay.Menu;
            h.leaveLabel = L("返回首页", "Modes", "返回首頁");
            System.Array.Clear(counts, 0, counts.Length);
            foreach (var gun in game.Board) if (gun != null) counts[gun.Type.Slot()]++;
            for (int i = 0; i < counts.Length; i++) h.Stock(i, counts[i], game.CanEdit && !Moving);
            var t = selected < 0 ? null : game.Board[selected];
            h.activeSlot = Focus >= 0 && game.Board[Focus] != null ? game.Board[Focus].Type.Slot() : -1;
            h.Selection(selected >= 0, t != null, game.CanEdit && !dragging && !Moving,
                selected >= 0 ? DefenseLayout.Slot(selected) : default);
            h.showInfo = t != null && overlay == Overlay.Info;
            h.showSale = t != null && overlay == Overlay.Sale;
            if (t != null)
            {
                h.Tower((int)t.Type, t.Level, TowerName(t.Type), rangeVisible, t.Refund, game.CanRecycle);
                h.canUpgrade = game.Match(selected);
                h.mergeLabel = L("合并", "Merge", "合併");
                h.recycleLabel = L("回收", "Recycle", "回收");
                h.upgradeCost = h.canUpgrade ? "×2 → 1" : "—";
                h.upgradeLabel = !h.hasNext ? Localization.Get("MAX") : h.canUpgrade ? h.mergeLabel :
                    L("缺同种同级塔", "No matching tower", "缺同種同級塔");
                h.sellLabel = game.CanRecycle ? h.recycleLabel + " " + h.refund :
                    L("满阵且无可合并时回收", "Recycle on full board with no pairs", "滿陣且無可合併時回收");
                h.saleHint = L("回收后无法撤销", "Recycling is final", "回收後無法撤銷") +
                    "  ·  #" + (selected + 1) + "    " + game.Gold + " → " + (game.Gold + t.Refund);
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
                values[2] = (gun.Type == AttackMode.Mortar ? Blind + "–" : "") + game.Range(gun).ToString("0.#");
                values[3] = game.Interval(gun).ToString("0.00") + "s";
                values[4] = (game.Attack(gun) / game.Interval(gun)).ToString("0.#");
            }
            Values(t, hud.current);
            if (hud.hasNext) { var next = t.Copy(); next.Level++; Values(next, hud.next); }
            hud.towerHint = Description(t) + (hud.hasNext ?
                L(" · 同种同级两座合一，可选增益", " · Merge a matching pair and choose a buff", " · 同種同級兩座合一，可選增益") : "");
        }
    }
}
