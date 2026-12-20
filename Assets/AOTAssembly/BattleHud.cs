using System;
using UnityEngine;

namespace FTProject.AOT
{
    // Only presentation data and commands cross the AOT / hot-update boundary.
    // Tower indexes follow the classic HUD order (0..5).
    public sealed class BattleHud
    {
        public const float NoticeSeconds = 2f, FlashSeconds = .65f, FloatSeconds = .7f;
        // The mode supplies exactly the cells its own rules reserve, including deployed towers.
        public bool[] blockedCells;
        public int activeSlot = -1, hoverSlot = -1;
        public Action<int> previewBuild;
        public int upgradeShortfall;
        public int currentSteps, previewSteps;
        // Equal lengths can still describe different routes.
        public bool routeChanged;
        public string placementIssue;
        public void Preview(int actualNodes, int candidateNodes, string issue)
        {
            currentSteps = Math.Max(0, actualNodes - 1);
            previewSteps = Math.Max(0, candidateNodes - 1);
            placementIssue = issue;
        }
        public bool showsStock;
        public string mergeLabel, recycleLabel;
        public Action<string> feedback;
        public const int TowerCount = TowerRoster.Count;
        public const int MaxGrade = TowerRoster.MaxGrade;
        public int gold, hp, maxHp, wave, waves;
        public float speed;
        public bool finished;
        public bool running, paused, canStart, canRestart, canPrevious, interactive;
        public string startLabel, primaryLabel, secondaryLabel, utilityLabel;
        public Action start, cycleSpeed, pause, menu, restart, previous, primary, secondary, utility;
        public readonly string[] prices = new string[TowerCount];
        public readonly bool[] available = new bool[TowerCount];
        public Action<int, bool> tower;
        public Action<int> build;
        public bool showBuild, showActions, canUpgrade, canSell;
        public Vector3 anchor;
        public string upgradeCost, refund;
        public Action upgrade, sell, more, dismiss, describe;
        public string upgradeLabel, sellLabel;
        public bool hasNext;
        public int refundAmount;
        public bool showMenu, showInfo, showSale, rangeVisible;
        public Action resume, reset, settings, leave, back, toggleRange, confirmSale;
        public string leaveLabel, towerName, saleHint, towerHint;
        public int towerType, level;
        public readonly string[] attributes = new string[5], current = new string[5], next = new string[5];

        public void Status(int coins, int life, int capacity, int waveNumber, int total, float rate,
            bool fighting, bool onPause, bool canPlay, bool retry, bool previousWave)
        {
            gold = coins;
            hp = life;
            maxHp = capacity;
            wave = waveNumber;
            waves = total;
            speed = rate;
            running = fighting;
            paused = onPause;
            canStart = !fighting && canPlay;
            canRestart = fighting && retry;
            canPrevious = waveNumber > 1 && previousWave;
        }

        readonly int[] amounts = new int[TowerCount];

        public void Price(int index, int price, bool allowed) =>
            Option(index, price, allowed && price >= 0 && gold >= price, false);

        public int Shortfall(int slot) => showsStock ? 0 : Math.Max(0, amounts[slot] - gold);

        public void Stock(int index, int count, bool allowed) => Option(index, count, allowed, true);

        void Option(int index, int amount, bool enabled, bool stock)
        {
            showsStock = stock;
            available[index] = enabled;
            if (prices[index] != null && amounts[index] == amount) return;
            amounts[index] = amount;
            prices[index] = stock ? "×" + amount : amount < 0 ? "—" : amount.ToString();
        }

        public void Selection(bool hasCell, bool occupied, bool editable, Vector3 position)
        {
            anchor = position;
            showBuild = editable && hasCell && !occupied;
            showActions = editable && occupied;
            if (!occupied) showInfo = showSale = false;
        }

        public void Tower(int type, int grade, string name, bool range, int sale, bool sellable)
        {
            towerType = type;
            level = grade;
            towerName = name;
            rangeVisible = range;
            hasNext = grade < MaxGrade;
            canSell = sellable;
            if (refund == null || refundAmount != sale) refund = "+" + sale;
            refundAmount = sale;
        }

        int cost = int.MinValue;
        public void Upgrade(int amount, bool allowed)
        {
            upgradeShortfall = allowed ? Math.Max(0, amount - gold) : 0;
            canUpgrade = allowed && amount >= 0 && gold >= amount;
            if (amount == cost) return;
            cost = amount;
            upgradeCost = amount >= 0 ? "−" + amount : null;
        }
    }

    public struct BattleContact
    {
        public Vector2 position;
        public int finger, count;
        public bool valid, down, up, held;
        public static bool IsTap(Vector2 position, Vector2 start) => (position - start).sqrMagnitude <= 12f * 12f;
    }

    public interface IBattleActor
    {
        Transform Hit { get; }
        Transform Health { get; }
        bool HasMotion { get; }
        void Impact();
        void Run(Quaternion heading, float distance, float delta, bool fresh, bool slowed, bool warning);
        bool PlayDeath(float age, float delta, float size, float height);
        void PrepareTower(int type, int grade);
        void Arrive(bool upgrade);
        void Track(Vector2 aim, bool tracking, bool fresh, float delta, float flameTime = -1);
        Vector3 OutletAt(int index, Quaternion rotation);
        Vector3 Muzzle { get; }
    }

    // 远征客户端仅引用 AOT 和领域程序集。战场实现留在 Runtime，模型与网格由场景统一管理。
    public interface IBattleSurface
    {
        Transform Root { get; }
        Vector3 World(float row, float col, float height);
        void BeginFrame(float delta);
        void EndFrame();
        void ClearAttacks();
        void Fire(IBattleActor tower, Vector2 aim, int shot, Vector3 hit, bool effects);
        void DrawTower(IBattleActor tower, float range, float halfAngle, float interval);
        void Missile(IBattleActor tower, Vector3 start, Vector3 position, Vector3 hit, int grade, bool effects);
        void Shell(Vector3 origin, Vector3 ground, float progress, int grade, float radius, bool effects);
        void Impact(AttackMode mode, Vector3 hit, int grade, float radius);
        void Slime(Vector3 point);
        void GroundRoute(System.Collections.Generic.IReadOnlyList<int> cells, bool preview);
        void Focus(int cell, bool occupied, bool valid, float outer, float inner);
        void Shadow(Vector3 position, float width, float depth, float opacity);
        void Bar(Vector3 anchor, float width, float height, float fill, Color color, float shield = 0);
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color);
        void Circle(Vector3 center, float radius, Color color, bool dashed);
    }

    public interface IBattleControls
    {
        IBattleAudio Audio { get; }
        BattleContact Contact { get; }
        int PickCell(Vector2 pixel);
        bool Navigate(ref Vector3 center, ref float zoom, bool overUI, bool placing, bool dragging);
        IBattleSurface Open(BattleHud hud, int rows, int cols, string[] tiles, int entry, int exit, int air);
        void Frame(Vector3 center, float zoom, bool side, bool grid);
        void Refresh();
        bool OverUI(Vector2 pixel);
        bool OverPrimary(Vector2 pixel);
        bool Confirming { get; }
        void Confirm(string title, string body, Action accepted);
        void ResetWave();
        void Close();
    }
}
