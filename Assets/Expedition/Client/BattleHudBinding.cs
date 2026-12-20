using System;
using UnityEngine;
using FTProject.AOT;

namespace Songfeng
{
    public sealed partial class ExpeditionView
    {
        readonly BattleHud hud = new BattleHud();
        bool quickPause;
        int resumedFrame = -1;

        void BindHud()
        {
            hud.start = () => { if (page == 6 && !quickPause && game.Editable && !game.Fighting) StartWave(); };
            hud.cycleSpeed = () =>
            {
                if (quickPause || page != 6) return;
                battleClock.CycleSpeed();
                controls.Audio.Play(FTProject.SoundCue.SpeedChange);
            };
            hud.pause = TogglePause;
            hud.menu = Pause;
            hud.resume = Back;
            hud.settings = () => Push(36);
            hud.leave = () => Push(56);
            hud.restart = () => AskRewind(run.wave);
            hud.previous = () => AskRewind(run.wave - 1);
            hud.dismiss = () => Cancel();
            hud.feedback = Toast;
            hud.tower = SelectKind;
            hud.build = i => Place(cell, Catalog.Kinds[i], false);
            hud.upgrade = () => Send("upgrade", g => g.Upgrade(selected), () => { arrivals.Add(game.Find(selected)); Toast(Title(game.Find(selected).kind) + "  Lv." + game.Find(selected).grade); controls.Audio.Play(FTProject.SoundCue.TowerUpgrade); });
            hud.sell = () => Push(8);
            hud.more = () => Push(7);
            hud.describe = () => DescribeTower(game.Find(selected));
            hud.back = Back;
            hud.toggleRange = () => ranges = !ranges;
            hud.confirmSale = () =>
            {
                int id = selected, before = run.gold;
                Send("sell", g => g.Sell(id), () =>
                {
                    Root(6);
                    Toast(L("出售返还 +", "Sold for +") + (run.gold - before));
                    controls.Audio.Play(FTProject.SoundCue.TowerSell);
                });
            };
        }

        void TogglePause()
        {
            if (page != 6 || fatal != null || controls.Confirming || store.Locked || background) return;
            // 切换战斗时钟时保留塔、选格、射程和正在进行的放置操作。
            quickPause = !quickPause;
            if (!quickPause) resumedFrame = Time.frameCount;
            timedChoice = null;
            battleClock.ClearPendingSteps();
        }

        void AskRewind(int wave)
        {
            if (!game.CanRewind(wave)) return;
            ReleasePointer();
            string title = wave == 0 ? L("重新开始本关", "Restart stage") :
                wave == run.wave ? L("重开本波", "Retry wave") : L("回退上一波", "Previous wave");
            string body = wave == 0 ? L("恢复入场时的生命和建造金，清除本关布阵和战报。", "Restore entry HP and gold and clear this stage’s towers and log.") :
                string.Format(L("恢复第 {0} 波开战前的塔阵、生命、建造金和词条，舍弃此后的进度。", "Return to the formation, HP, gold and effects before wave {0}? Later progress will be lost."), wave);
            controls.Confirm(title, body, () => Send("rewind", g => g.Rewind(wave), () =>
            {
                battleClock.ClearPendingSteps();
                controls.ResetWave();
                arrivals.Clear();
                ClearBursts();
                pool.UpdateDeaths(effectTime, clear: true);
                invalid = -1;
                Cancel();
                Bind();
            }));
        }

        void SelectKind(int index, bool dragging)
        {
            string kind = Catalog.Kinds[index];
            if (page != 6 || !game.Editable || !run.loadout.Contains(kind) || run.gold < game.Price(kind)) return;
            bool deselect = !dragging && placing == kind;
            Cancel();
            if (deselect) return;
            placing = kind;
            Toast(dragging ? L("拖至可建格松手，拖回底栏取消", "Release on a tile to build or drag back to cancel") :
                L("点格建造，再点同一塔取消", "Tap a tile to build or tap this tower again to cancel"));
            if (!dragging) return;
            blocked = false;
            pressed = drag = consumed = true;
            var input = controls.Contact;
            press = input.position;
            if (input.up) SinglePointer(input, OverHud(input.position));
        }

        void RefreshHud()
        {
            var h = hud;
            h.Status(run.gold, run.life, run.maxLife, run.wave, game.map.waveNumbers.Length,
                battleClock.Speed, game.Fighting, quickPause, game.Editable,
                game.Fighting && game.CanRewind(run.wave), run.wave > 1 && game.CanRewind(run.wave - 1));
            h.interactive = page == 6 && !store.Locked && !background && !controls.Confirming;
            h.startLabel = game.Fighting ? L("剩余 ", "Left ") + (run.pending.Count + run.mobs.Count) :
                run.phase == "reveal" ? L("选择效果", "Pick effect") : L("开始", "Start");
            h.showMenu = page == 24;
            h.reset = game.CanRewind(0) ? (Action)RestartChapter : null;
            h.leaveLabel = L("远征选项", "Run options");
            for (int i = 0; i < Catalog.Kinds.Length; i++)
            {
                string kind = Catalog.Kinds[i];
                bool carried = run.loadout.Contains(kind);
                h.Price(i, carried ? game.Price(kind) : -1, game.Editable);
            }
            var t = game.Find(selected);
            h.activeSlot = game.Editable ? Array.IndexOf(Catalog.Kinds, placing ?? t?.kind) : -1;
            var candidatePath = Planning ? Candidate(PlacementCell) : null;
            h.Preview(run.path.Count, candidatePath?.Count ?? 0,
                Planning && PlacementCell >= 0 && candidatePath == null ? BlockReason(PlacementCell) : null);
            h.routeChanged = candidatePath != null && rerouted;
            h.Selection(cell >= 0 && selected == 0, t != null, game.Editable && page == 6,
                cell >= 0 ? World(terrain.P(cell), 0) : default);
            h.showInfo = t != null && page == 7;
            h.showSale = t != null && page == 8;
            if (t != null)
            {
                h.Tower((int)t.Mode, t.grade, Title(t.kind), ranges,
                    Math.Min(9999 - run.gold, game.Refund(t)), game.Editable);
                h.Upgrade(game.UpgradeCost(t), game.Editable);
                if (h.showSale) h.saleHint = L("实付 ", "Paid ") + t.paid + L("  ·  返还 ", "  ·  Refund ") +
                    game.RefundPercent(t) + "%    " + run.gold + " → " + (run.gold + h.refundAmount) +
                    (game.Refund(t) > h.refundAmount ? L(" · 已达上限", " · Gold cap") : "");
            }
            controls.Refresh();
        }

        void RestartChapter() => AskRewind(0);

        void DescribeTower(Tower t)
        {
            bool glue = t.Mode == FTProject.AttackMode.Glue;
            var keys = hud.attributes;
            keys[0] = L("等级", "Grade");
            keys[1] = glue ? L("减速", "Slow") : L("基础伤害", "Base DMG");
            keys[2] = L("射程", "Range");
            keys[3] = L("攻击间隔", "Interval");
            keys[4] = glue ? L("基础射程", "Base range") : L("基础秒伤", "Base DPS");
            void Values(Tower a, string[] values)
            {
                var cfg = book.Stats(a.kind, a.grade);
                values[0] = a.grade.ToString();
                values[1] = glue ? cfg.special.ToString("0.#") + "%" : cfg.damage.ToString("0.##");
                values[2] = (a.Mode == FTProject.AttackMode.Mortar ? game.Inner(a).ToString("0.#") + "–" : "") + game.Range(a).ToString("0.##");
                values[3] = game.Interval(a).ToString("0.00") + "s";
                values[4] = (glue ? cfg.radiusCells : cfg.damage / Math.Max(.001, game.Interval(a))).ToString("0.#");
            }
            Values(t, hud.current);
            if (hud.hasNext) { var next = t.Copy(); next.grade++; Values(next, hud.next); }
            var current = book.Stats(t.kind, t.grade);
            hud.towerHint = t.Mode == FTProject.AttackMode.Mortar ? L("爆炸半径 ", "Blast radius ") + current.special :
                t.Mode == FTProject.AttackMode.Missile ? L("追踪速度 ", "Homing speed ") + current.special :
                t.Mode == FTProject.AttackMode.Flame ? L("扇角 ", "Cone ") + game.Cone(t) + "°" : L(current.rule, Words.Role(t.kind));
        }
    }
}
