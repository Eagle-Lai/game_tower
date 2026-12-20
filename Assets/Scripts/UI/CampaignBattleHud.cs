using FTProject.AOT;
using UnityEngine;

namespace FTProject
{
    // 经典战役只负责把关卡状态和指令接到共用战斗界面。
    internal sealed class CampaignBattleHud
    {
        internal readonly BattleHud Hud = new BattleHud();
        readonly GameFlowManager flow;
        readonly int[] prices = new int[BattleHud.TowerCount];
        BaseTower selected;
        int lastGold = -1, lastGrade, lastCountdown;
        Language lastLanguage;
        string startKey = "Start";
        bool nextWave, victory;

        internal CampaignBattleHud(GameFlowManager owner)
        {
            flow = owner;
            for (int i = 0; i < prices.Length; i++)
                prices[i] = Configs.GetTowerByTypeAndLevelSilent(i + 1, 1)?.Prices ?? -1;

            Hud.feedback = text => EventDispatcher.TriggerEvent<string>(EventName.ShowTipEvent, text);
            Hud.start = () => EventDispatcher.TriggerEvent(EventName.StartRoundRequestEvent);
            Hud.cycleSpeed = () => EventDispatcher.TriggerEvent<float>(
                EventName.GameSpeedChangeRequestEvent, GameClock.NextTier(GameClock.Speed));
            Hud.pause = () => EventDispatcher.TriggerEvent(EventName.PauseToggleRequestEvent);
            Hud.menu = () => EventDispatcher.TriggerEvent(EventName.PauseRequestEvent);
            Hud.restart = () => EventDispatcher.TriggerEvent(EventName.RestartWaveRequestEvent);
            Hud.previous = () => EventDispatcher.TriggerEvent(EventName.RestartPreviousWaveRequestEvent);
            Hud.resume = () => EventDispatcher.TriggerEvent(EventName.ResumeRequestEvent);
            Hud.settings = () => EventDispatcher.TriggerEvent(EventName.OpenSettingsRequestEvent);
            Hud.reset = () => Confirm("Restart Level", "Restart this level?", EventName.RestartLevelRequestEvent);
            Hud.leave = () => Confirm("Back to Levels", "Leave this battle?", EventName.QuitToSelectRequestEvent);
            Hud.tower = (index, drag) => EventDispatcher.TriggerEvent<int,int>(
                drag ? EventName.TowerDragBeginEvent : EventName.BuildTowerRequestEvent, index + 1, 1);
            Hud.build = Build;
            Hud.previewBuild = slot => TowerPlacement.Instance?.PreviewBuildOption(slot);
            Hud.dismiss = () => TowerPlacement.Instance?.Deselect();
            Hud.upgrade = () => Request(EventName.TowerUpgradeRequestEvent);
            Hud.sell = () => Request(EventName.TowerSellRequestEvent);
            Hud.more = () => Hud.showInfo = true;
            Hud.describe = () => Describe(Hud, selected.Config, Localization.Get);
            Hud.back = () => { if (Hud.showSale) Hud.showSale = false; else Hud.showInfo = false; };
            Hud.toggleRange = () => TowerPlacement.Instance.SetSelectedRange(selected, !Hud.rangeVisible);
            Hud.confirmSale = () =>
            {
                Hud.showSale = Hud.showInfo = false;
                Request(EventName.TowerSellConfirmEvent);
            };
        }

        internal static void Confirm(string title, string message, string command)
        {
            var label = Localization.Get(title) ?? title;
            ConfirmView.Show(label, Localization.Get(message) ?? message, ConfirmType.Warning,
                () => EventDispatcher.TriggerEvent(command), label, Localization.Get("Cancel") ?? "Cancel");
        }

        void Request(string command)
        {
            if (selected && TowerPlacement.Instance && selected == TowerPlacement.Instance.SelectedTower)
                EventDispatcher.TriggerEvent<BaseTower>(command, selected);
        }

        internal void Sell(BaseTower tower)
        {
            if (tower && tower == selected) Hud.showSale = true;
        }

        static void Build(int index)
        {
            var placement = TowerPlacement.Instance;
            var cell = placement ? placement.BuildCell : null;
            if (cell == null) return;
            if (!cell.IsBuildable || cell.HasTower)
            {
                GameAudio.Play(SoundCue.TowerBuildFail);
                EventDispatcher.TriggerEvent<string>(EventName.ShowTipEvent,
                    Localization.Get(cell.HasTower ? "Tower already there" : "Not Buildable Here"));
                placement.ClearGroundFocus();
                return;
            }
            if (TowerManager.Instance.TryBuild(index + 1, 1, cell.Row, cell.Col) != null)
                placement.ClearGroundFocus();
            else GameAudio.Play(SoundCue.TowerBuildFail);
        }

        internal void WaveCleared() => nextWave = true;
        internal void WaveRestored() => nextWave = false;
        internal void Finish(bool won) => victory = won;

        internal void Refresh(int countdown)
        {
            var player = PlayerDataManager.Instance;
            var placement = TowerPlacement.Instance;
            var cell = placement ? placement.BuildCell : null;
            var tower = placement ? placement.SelectedTower : null;
            bool built = tower && tower.IsBuilt && tower.Config != null;
            var h = Hud;
            h.finished = flow.State == GameFlowState.GameOver;
            h.Status(player.Gold, player.Hp, player.MaxHp, flow.CurrentRoundIndex, flow.Level.RoundCount,
                GameClock.Speed, flow.State == GameFlowState.RoundRunning, flow.PlayerPaused,
                flow.State == GameFlowState.Preparing, flow.CanRestartCurrentWave, flow.CanRestartPreviousWave);
            h.interactive = !h.finished && !GameClock.InBackground;
            if (h.finished) h.showInfo = h.showSale = false;
            string key = h.finished ? (victory ? "Cleared" : "Failed") : h.running ? "In Progress" :
                countdown > 0 ? "Next Wave ({0})" : nextWave ? "Next Wave" : "Start";
            bool translated = lastLanguage != LanguageManager.Current;
            if (key != startKey || translated || lastCountdown != countdown || h.startLabel == null)
            {
                startKey = key;
                lastCountdown = countdown;
                h.startLabel = countdown > 0 && !h.running && !h.finished
                    ? Localization.Get(key, countdown) ?? string.Format(key, countdown)
                    : Localization.Get(key) ?? key;
            }
            for (int i = 0; i < prices.Length; ++i)
            {
                h.Price(i, prices[i], placement);
            }
            h.activeSlot = built ? tower.Config.Type - 1 : placement ? placement.ActiveSlot : -1;
            var path = AStarManager.Instance;
            h.Preview(path?.CurrentPathLength ?? 0, path?.PreviewPathWorld?.Length ?? 0,
                placement ? placement.PlacementIssue : null);
            h.routeChanged = flow.pathArrowView && flow.pathArrowView.VisiblePreviewCount > 0;
            h.Selection(cell != null, built, true, built ? BattleProjection.Anchor(tower.Position)
                : cell != null ? BattleProjection.Anchor(cell.Center) : default);
            if (built)
            {
                h.rangeVisible = placement.SelectedRangeVisible;
                if (selected != tower || lastGold != player.Gold || lastGrade != tower.Config.Level || translated)
                    ReadTower(h, tower);
                lastGrade = tower.Config.Level;
            }
            selected = tower;
            lastGold = player.Gold;
            lastLanguage = LanguageManager.Current;
        }

        internal static void ReadTower(BattleHud h, BaseTower tower)
        {
            var cfg = tower.Config;
            var next = cfg.IsMaxLevel ? null : Configs.GetNextLevel(cfg);
            int refund = TowerManager.RefundOf(tower);
            h.Tower(cfg.Type, cfg.Level, cfg.DisplayName, h.rangeVisible, refund, true);
            h.hasNext = next != null;
            h.Upgrade(next?.Prices ?? -1, true);
            h.upgradeLabel = cfg.IsMaxLevel ? Localization.Get("MAX") : next == null
                ? Localization.Get("No Next Level") : Localization.Get("Upgrade ({0})", next.Prices);
            h.sellLabel = Localization.Get("Sell (+{0})", refund);
            h.towerHint = TowerPresentation.Description(cfg, Localization.Get);
            int percent = tower.InvestedGold > 0 ? Mathf.RoundToInt(refund * 100f / tower.InvestedGold) : 0;
            h.saleHint = (Localization.Get("Refund {0}%", percent) ?? "Refund " + percent + "%") +
                "    ·    " + (Localization.Get("This cannot be undone.") ?? "This cannot be undone.");
        }

        internal static void Describe(BattleHud h, TowerConfig current, System.Func<string,string> translate)
        {
            Describe(h, current, current.IsMaxLevel ? null : Configs.GetNextLevel(current), translate);
        }

        internal static void Describe(BattleHud h, TowerConfig current, TowerConfig next, System.Func<string,string> translate)
        {
            string Tr(string key) => translate(key) ?? key;
            h.towerType = current.Type;
            h.level = current.Level;
            h.towerName = Tr(current.Name);
            h.hasNext = next != null;
            for (int i = 0; i < h.attributes.Length; i++)
            {
                string Value(TowerConfig cfg)
                {
                    if (i == 0) return cfg.Level.ToString();
                    if (i == 4) return (cfg.CooldownSec <= 0 ? 0f : cfg.Power / cfg.CooldownSec).ToString("0.#");
                    return TowerPresentation.AttributeValue(cfg, i - 1, Tr);
                }
                h.attributes[i] = i == 0 ? Tr("Grade") : i == 4 ? (current.IsGlue ? null : "DPS")
                    : Tr(TowerPresentation.AttributeKey(current, i - 1));
                h.current[i] = Value(current);
                h.next[i] = next != null ? Value(next) : "";
            }
        }
    }
}
