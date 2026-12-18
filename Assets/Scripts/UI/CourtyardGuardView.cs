using UnityEngine;
using FTProject.AOT;
using static FTProject.CourtyardGuard;

namespace FTProject
{
    // Scene-local presentation. All navigation goes through the same port as the other modes.
    public sealed partial class CourtyardGuardView : MonoBehaviour
    {
        public Font font, bodyFont;
        public Texture2D[] art, towers, enemies;

        static readonly Rect ContinueButton = new Rect(755, 545, 208, 60);
        static readonly Rect RestartButton = new Rect(536, 545, 208, 60);
        static readonly Rect LeaveButton = new Rect(317, 545, 208, 60);
        static readonly Rect RetryButton = new Rect(658, 565, 278, 63);
        static readonly Rect HomeButton = new Rect(344, 565, 278, 63);
        static Rect Choice(int i) => new Rect(181 + i * 475, 406, 443, 253);
        static Rect Center(Vector2 p, float w, float h) => new Rect(p.x - w/2, p.y - h/2, w, h);
        Vector2 rawPointer;
        int PickSlot() => DefenseLayout.Pick(fieldCamera, rawPointer);

        ModeSkin skin;
        CourtyardGuard game;
        Language locale;
        bool muted, pressed, dragging, returning;
        Vector2 start, pointer;
        int selected = -1, origin = -1, finger = -1;
        int Focus => dragging ? origin : selected;
        bool Recycling => dragging && game.CanRecycle;
        bool OverRecycle => Recycling && controls.OverPrimary(rawPointer);
        string notice;
        float uiTime, expires, revealUntil, hitWall, returnErrorUntil;
        AttackMode revealed;
        bool giftDelivered;
        AttackMode giftKind;
        int giftSlot;

        string L(string zh, string en, string tw) =>
            locale == Language.English ? en : locale == Language.ChineseTraditional ? tw : zh;

        void Awake()
        {
            controls = ModePort.CreateBattleControls?.Invoke();
            BindHud();
            locale = ModePort.Locale;
            Restart();
        }
        void ReleaseMatch()
        {
            CancelPointer();
            game?.Close();
            game = null;
            controls?.Audio?.StopEffects();
            ReleaseModels();
            skin?.Release();
            skin = null;
            ClearFeedback();
        }
        void Restart()
        {
            ReleaseMatch();
            skin = new ModeSkin(art, font, bodyFont);
            game = new CourtyardGuard { Sound = controls.Audio.Play, Placed = OnPlaced, Impact = OnImpact, Detonated = OnDetonated };
            selected = -1;
            notice = null;
            muted = giftDelivered = returning = false;
            controls.Audio.SetState(null, false);
            revealUntil = uiTime = expires = returnErrorUntil = 0;
            hitWall = -10;
            overlay = Overlay.None;
            rangeVisible = true;
            PrepareModels();
            System.Array.Clear(arrivals, 0, arrivals.Length);
        }
        void OnDestroy() => ReleaseMatch();
        void Notify(string message)
        {
            notice = message;
            expires = uiTime + 1.65f;
        }
        void Land(int slot)
        {
            arrivals[slot] = true;
        }
        void OnPlaced(int slot, bool gift)
        {
            Land(slot);
            var kind = game.Board[slot].Type;
            if (gift)
            {
                giftDelivered = true;
                giftKind = kind;
                giftSlot = slot;
                return;
            }
            revealed = kind;
            revealUntil = uiTime + 1.35f;
            Pop(ToPanel(DefenseLayout.Slot(slot)), "-" + Price, 0xffdd72);
        }
        void AnnounceGift()
        {
            if (!giftDelivered || game.Choosing) return;
            giftDelivered = false;
            Notify(L("赠塔已入阵 · ", "Free tower deployed · ", "贈塔已入陣 · ") + TowerName(giftKind));
        }
        void Home()
        {
            if (game.Choosing || ModePort.Busy) return;
            CancelPointer();
            controls.Audio.StopEffects();
            returning = true;
            ModePort.Visit?.Invoke("ModeHub", null);
        }
        void CancelPointer()
        {
            pressed = dragging = false;
            finger = origin = -1;
        }
        void Pause(bool value)
        {
            CancelPointer();
            returnErrorUntil = 0;
            game.SetPaused(value);
            controls.Audio.SetState(null, game.Paused, muted);
        }
        void Back()
        {
            CancelPointer();
            if (game.Choosing) return;
            if (game.Finished || !modelsReady) Home();
            else if (overlay != Overlay.None) CloseOverlay();
            else if (game.Paused) Pause(false);
            else if (selected >= 0) selected = -1;
            else if (game.Phase == Stage.Ready) Home();
            else OpenMenu();
        }
        void OnApplicationFocus(bool focus)
        {
            if (focus || game == null) return;
            CancelPointer();
            if (!game.Locked && game.Phase != Stage.Ready) Pause(true);
        }
        void OnApplicationPause(bool paused) { if (paused) OnApplicationFocus(false); }

        static float Scale(Rect safe) => Mathf.Min(safe.width/1280, safe.height/720);
        void Update()
        {
            if (ModePort.Busy || controls != null && controls.Confirming) { CancelPointer(); return; }
            if (returning)
            {
                returning = false;
                // A successful single-scene transition destroys this view. Only a failed visit returns here.
                if (ModePort.Error != null) returnErrorUntil = Time.unscaledTime + 2.5f;
            }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) { Back(); return; }
            if (overlay != Overlay.None && overlay != Overlay.Stats) return;
            if (modelsReady && !game.Locked)
            {
                float dt = Time.unscaledDeltaTime;
                uiTime += dt;
                AdvanceFeedback();
                Stage before = game.Phase;
                game.Advance(dt);
                if (before != game.Phase)
                {
                    CancelPointer();
                    selected = -1;
                    revealUntil = 0;
                    if (game.Finished) return;
                }
            }
            if (!pressed && modelsReady && Keyboard()) return;
            var safe = Screen.safeArea;
            float scale = Scale(safe);
            var input = BattlePointer.Contact;
            if (scale <= 0 || !input.valid) { CancelPointer(); return; }
            bool down = input.down, up = input.up;
            Vector2 point = input.position;
            int id = input.finger;
            rawPointer = point;
            if (down && modelsReady && !game.Choosing && !game.Finished && overlay == Overlay.None && controls.OverUI(point)) return;
            if (pressed && id != finger) { CancelPointer(); return; }
            pointer = new Vector2(640 + (point.x-safe.center.x)/scale, 360 + (safe.center.y-point.y)/scale);
            if (down)
            {
                returnErrorUntil = 0;
                pressed = true;
                finger = id;
                start = pointer;
                origin = game.Locked || !modelsReady ? -1 : PickSlot();
            }
            if (!pressed) return;
            if (origin >= 0 && game.Board[origin] != null && Vector2.Distance(start, pointer) > 9)
                dragging = true;
            if (!up) return;
            if (dragging && !game.Locked)
            {
                if (OverRecycle) Recycle(origin);
                else if (!controls.OverUI(point)) Move(origin, PickSlot());
                selected = -1;
            }
            else if (!dragging) Tap();
            CancelPointer();
        }

        bool Keyboard()
        {
            if (game.Choosing)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) Pick(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) Pick(1);
                else return false;
                return true;
            }
            if (Input.GetKeyDown(KeyCode.P) && !game.Finished) { CloseOrPause(); return true; }
            if (!game.Locked && Input.GetKeyDown(KeyCode.S)) { Summon(); return true; }
            if (!Input.GetKeyDown(KeyCode.Space)) return false;
            if (game.Finished) Restart();
            else if (game.Paused) CloseOrPause();
            else if (game.Phase == Stage.Fighting) Pause(true);
            else StartWave();
            return true;
        }
        void Move(int from, int to)
        {
            if (to < 0 || from == to) return;
            revealUntil = 0;
            game.Move(from, to);
            if (game.Choosing)
            {
                Land(to);
                notice = null;
            }
        }
        void Pick(int i)
        {
            Bonus bonus = game.Choices[i];
            game.Choose(i);
            Notify(Effect(bonus));
            if (giftDelivered)
            {
                Pop(ToPanel(DefenseLayout.Slot(giftSlot)), L("赠塔", "Free", "贈塔"), 0xffdf73);
                giftDelivered = false;
            }
        }
        void StartWave()
        {
            game.StartWave();
            selected = -1;
            revealUntil = 0;
            if (game.Phase == Stage.Ready) Notify(L("请先召唤防御塔", "Summon a tower first", "請先召喚防禦塔"));
        }
        void Summon()
        {
            if (game.CanRecycle)
                Notify(L("拖动一座塔到召唤区回收", "Drag a tower to the summon area to recycle", "拖動一座塔到召喚區回收"));
            else if (game.Full)
            {
                selected = -1;
                Notify(L("塔位已满，合并发光的同种同级塔", "Full board. Merge the highlighted pair", "塔位已滿，合併發光的同種同級塔"));
            }
            else if (game.Gold < Price)
                Notify(L("金币不足，击败怪物可获得金币", "Defeat enemies to earn gold", "金幣不足，擊敗怪物可獲得金幣"));
            else
            {
                notice = null;
                game.Summon(selected);
                selected = -1;
                if (game.Gift) Notify(L("赠塔待入阵，腾出塔位自动补发", "Free tower pending until a slot opens", "贈塔待入陣，騰出塔位自動補發"));
                else AnnounceGift();
            }
        }
        bool Click(Rect rect) => rect.Contains(start) && rect.Contains(pointer);
        void Tap()
        {
            if (game.Choosing)
            {
                for (int i = 0; i < 2; i++)
                    if (Click(Choice(i))) Pick(i);
                return;
            }
            if (game.Finished || !modelsReady)
            {
                if (Click(HomeButton)) Home();
                else if (Click(RetryButton)) Restart();
                return;
            }
            if (overlay == Overlay.Stats)
            {
                if (Click(LeaveButton)) Home();
                else if (Click(RestartButton)) Restart();
                else if (Click(ContinueButton)) CloseOverlay();
                return;
            }
            if (game.Paused) return;
            rangeVisible = true;
            revealUntil = 0;
            if (origin < 0 || PickSlot() != origin || selected == origin) selected = -1;
            else if (selected >= 0 && game.Board[selected] != null)
            {
                Move(selected, origin);
                selected = -1;
            }
            else selected = origin;
        }

        string TowerName(AttackMode type)
        {
            switch (type)
            {
                case AttackMode.Gatling: return L("加特林", "Gatling", "加特林");
                case AttackMode.Missile: return L("导弹", "Missile", "導彈");
                case AttackMode.Glue: return L("胶水", "Glue", "膠水");
                case AttackMode.Tesla: return L("特斯拉", "Tesla", "特斯拉");
                case AttackMode.Flame: return L("喷火", "Flame", "噴火");
                default: return L("迫击炮", "Mortar", "迫擊炮");
            }
        }
        string Trait(AttackMode type)
        {
            switch (type)
            {
                case AttackMode.Gatling: return L("连射", "Rapid fire", "連射");
                case AttackMode.Missile: return L("追踪", "Homing", "追蹤");
                case AttackMode.Glue: return L("减速", "Slow", "減速");
                case AttackMode.Tesla: return L("闪电", "Lightning", "閃電");
                case AttackMode.Flame: return L("灼烧", "Burn", "灼燒");
                default: return L("轰炸", "Blast", "轟炸");
            }
        }

        string Effect(Bonus bonus)
        {
            switch (bonus)
            {
                case Bonus.Power: return L("全塔伤害 +5%", "Tower damage +5%", "全塔傷害 +5%");
                case Bonus.Haste: return L("全塔攻速 +5%", "Attack speed +5%", "全塔攻速 +5%");
                case Bonus.Range: return L("全塔射程 +5%", "Tower range +5%", "全塔射程 +5%");
                case Bonus.Runner: return L("对快速怪物伤害 +15%", "Fast enemy damage taken +15%", "對快速怪物傷害 +15%");
                case Bonus.Elite: return L("对精英和首领伤害 +15%", "Elite and boss damage taken +15%", "對精英和首領傷害 +15%");
                case Bonus.Ambush: return L("对减速目标伤害 +15%", "Slowed enemy damage taken +15%", "對減速目標傷害 +15%");
                default: return L("立即恢复 600 城防", "Restore 600 HP", "立即恢復 600 城防");
            }
        }

        string EnemyName(int type)
        {
            switch (type)
            {
                case 0: return L("普通", "Basic", "普通");
                case 1: return L("快速", "Fast", "快速");
                case 2: return L("精英", "Elite", "精英");
                default: return L("首领", "Boss", "首領");
            }
        }
        string Description(Gun gun)
        {
            switch (gun.Type)
            {
                case AttackMode.Gatling: return L("高速连射，优先拦截前排", "Rapid fire at the front line", "高速連射，優先攔截前排");
                case AttackMode.Missile: return L("远程追踪单体，无溅射", "Homing, single target only", "遠程追蹤單體，無濺射");
                case AttackMode.Glue: return L("单体持续减速 ", "Slows one enemy by ", "單體持續減速 ") + gun.SlowPercent + "%";
                case AttackMode.Tesla: return L("单体闪电，优先精英和首领", "Lightning favors elites and bosses", "單體閃電，優先精英和首領");
                case AttackMode.Flame: return L("近距离扇形持续灼烧", "Burns enemies in a close cone", "近距離扇形持續灼燒");
                default: return L("预判落点轰炸，内圈为盲区", "Predictive blast, inner blind spot", "預判落點轟炸，內圈為盲區");
            }
        }

        void Paint()
        {
            EnsureMasks();
            DrawFeedback();
            bool modal = game.Choosing || game.Finished || !modelsReady || overlay == Overlay.Stats;
            if (modal) Dialog();
            else if (overlay == Overlay.None && !game.Paused && !controls.Confirming) Guide();
            if (ModePort.Busy) Toast(L("正在切换…", "Loading…", "正在切換…"), modal ? 685 : 570);
            else if (Time.unscaledTime < returnErrorUntil)
                Toast(L("返回失败，请重试", "Unable to return. Try again.", "返回失敗，請重試"), modal ? 685 : 570);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var safe = Screen.safeArea;
            float scale = Scale(safe);
            if (scale <= 0) return;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.center.x - 640*scale, Screen.height - safe.center.y - 360*scale),
                Quaternion.identity, Vector3.one*scale);
            GUI.BeginGroup(new Rect(0,0,1280,720));
            try { Paint(); }
            finally
            {
                GUI.EndGroup();
                GUI.matrix = old;
            }
        }
    }
}
