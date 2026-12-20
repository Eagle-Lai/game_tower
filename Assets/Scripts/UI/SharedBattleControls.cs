using System;
using System.Collections.Generic;
using FTProject.AOT;
using UnityEngine;

namespace FTProject
{
    // One instance per Main scene. Non-campaign rules never subscribe to campaign
    // transactions or update its save. They supply the state of the existing views.
    internal sealed class SharedBattleControls : IBattleControls
    {
        readonly Transform root;
        BattleStage stage;
        HudView view;
        BattleHud hud;
        CameraController camera;
        TacticalForgeLayout layout;
        int rows, cols;
        Vector2 origin;
        int infoLevel, infoType, infoGold;
        bool infoRange, infoUpgrade, infoSell, menuPaused;
        float infoRefresh;
        Language language;

        internal SharedBattleControls(Transform root) => this.root = root;
        public IBattleAudio Audio { get; internal set; }
        public BattleContact Contact => BattlePointer.Contact;
        public bool OverUI(Vector2 pixel) => BattlePointer.OverUI(pixel);
        public bool OverPrimary(Vector2 pixel) => view && view.OverPrimary(pixel);
        public bool Confirming => ConfirmView.ClosedFrame == Time.frameCount || UIManager.Instance.IsOpen(ConfirmView.LogicalName);

        internal static string MissingGold(int amount) =>
            (LanguageManager.Current == Language.English ? "Need " + amount + " more gold" :
            (LanguageManager.Current == Language.ChineseTraditional ? "金幣不足，還差 " : "金币不足，还差 ") + amount);

        internal void OpenCampaign(BattleHud bindings, LevelConfig level, LevelMapConfig map, float cell, Vector2 corner)
        {
            OpenStage(bindings, map.Rows, map.Cols, cell, corner, BattleModelCatalog.LevelKeys(level));
        }

        public IBattleSurface Open(BattleHud bindings, int height, int width, string[] tiles, int entry, int exit, int air)
        {
            IEnumerable<string> keys = tiles == null ? BattleModelCatalog.TowerKeys() : Array.Empty<string>();
            OpenStage(bindings, height, width, 1, BoardGeometry.Origin(height, width, 1), keys);
            try
            {
                stage.BuildMode(height, width, tiles, entry, exit, air);
                return stage;
            }
            catch
            {
                Close();
                throw;
            }
        }

        void OpenStage(BattleHud bindings, int height, int width, float cell, Vector2 corner, IEnumerable<string> keys)
        {
            Close();
            hud = bindings;
            rows = height;
            cols = width;
            origin = corner;
            BattlePointer.Reset();
            try
            {
                stage = BattleStage.OpenStage(root, cell, keys);
                camera = CameraController.Instance;
                if (!camera) throw new InvalidOperationException("Main camera controller missing");
                camera.FitBoard(rows, cols, cell, BoardGeometry.BoardCenter(rows, cols, cell, origin));
                view = UIManager.Instance.Open<HudView>(HudView.LogicalName, UILayout.NormalPanel);
                if (!view) throw new InvalidOperationException("E-HUD");
                layout = view.GetComponent<TacticalForgeLayout>();
                view.BindMode(hud);
                if (layout) layout.Refresh();
            }
            catch
            {
                Close();
                throw;
            }
        }

        public int PickCell(Vector2 pixel)
        {
            return stage && BoardGeometry.ScreenToCell(pixel, stage.Cell, origin, rows, cols, out int r, out int c)
                ? r * cols + c : -1;
        }

        public bool Navigate(ref Vector3 center, ref float zoom, bool overUI, bool placing, bool dragging)
            => stage && camera.NavigateView(ref center, ref zoom, overUI, placing, dragging);

        public void Frame(Vector3 center, float zoom, bool side, bool grid)
        {
            if (!stage) return;
            if (layout) layout.SetBattleSidePanel(side);
            camera.SetView(center, zoom);
            stage.SetBoardView(grid);
            stage.ShowBuildGrid(grid, rows, cols, origin, blocked: hud.blockedCells);
        }

        public void Confirm(string title, string body, Action accepted)
        {
            if (!Confirming && !ModePort.Busy)
                ConfirmView.Show(title, body, ConfirmType.Warning, accepted, null, null);
        }

        internal static bool HasModal
        {
            get
            {
                var ui = UIManager.Instance;
                return ConfirmView.ClosedFrame == Time.frameCount || ui.IsOpen(TowerInfoView.LogicalName) || ui.IsOpen(SellConfirmView.LogicalName)
                    || ui.IsOpen(PauseView.LogicalName) || ui.IsOpen(SettingView.LogicalName)
                    || ui.IsOpen(GameIntroView.LogicalName) || ui.IsOpen(LevelClearView.LogicalName)
                    || ui.IsOpen(ConfirmView.LogicalName);
            }
        }

        static void SyncPanel<T>(string key, bool visible, bool changed, BattleHud model) where T : BattlePanel
        {
            var ui = UIManager.Instance;
            if (!visible)
            {
                ui.Close(key);
                return;
            }
            if (changed || !ui.IsOpen(key))
                ui.Open<T>(key, UILayout.NormalPanel)?.BindMode(model);
        }

        public void Refresh()
        {
            if (!view) return;
            if (camera.ManualView && LanguageManager.Current != ModePort.Locale)
                LanguageManager.InitializeForLanguage(ModePort.Locale);
            bool translated = language != LanguageManager.Current;
            language = LanguageManager.Current;
            bool changed = translated || infoLevel != hud.level || infoType != hud.towerType ||
                infoGold != hud.gold || infoRange != hud.rangeVisible ||
                infoUpgrade != hud.canUpgrade || infoSell != hud.canSell;
            // Effective expedition intervals can change while the details panel is open.
            if (hud.showInfo && Time.unscaledTime >= infoRefresh)
            {
                infoRefresh = Time.unscaledTime + .25f;
                changed = true;
            }
            SyncPanel<PauseView>(PauseView.LogicalName, hud.showMenu, translated || menuPaused != hud.paused, hud);
            SyncPanel<TowerInfoView>(TowerInfoView.LogicalName, hud.showInfo, changed, hud);
            SyncPanel<SellConfirmView>(SellConfirmView.LogicalName, hud.showSale, changed, hud);
            menuPaused = hud.paused;
            infoUpgrade = hud.canUpgrade;
            infoSell = hud.canSell;
            infoLevel = hud.level;
            infoType = hud.towerType;
            infoRange = hud.rangeVisible;
            infoGold = hud.gold;
            view.RefreshMode();
        }

        public void ResetWave()
        {
            CloseTowerPanels();
            if (view) view.CancelTowerPress();
            BattlePointer.Reset();
            if (stage) stage.ClearTransient();
            Audio?.StopEffects();
        }

        void CloseTowerPanels()
        {
            if (hud != null) hud.showInfo = hud.showSale = false;
            UIManager.Instance.Close(SellConfirmView.LogicalName);
            UIManager.Instance.Close(TowerInfoView.LogicalName);
        }

        public void Close()
        {
            if (hud == null) return;
            CloseTowerPanels();
            hud.showMenu = false;
            hud = null;
            var ui = UIManager.Instance;
            ui.Close(ConfirmView.LogicalName);
            ui.Close(PauseView.LogicalName);
            ui.Close(HudView.LogicalName);
            if (stage && BattleStage.Current == stage) BattleStage.Close();
            BattlePointer.Reset();
            stage = null;
            layout = null;
            camera = null;
            view = null;
        }
    }
}
