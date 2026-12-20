using System;
using System.Collections.Generic;
using UnityEngine;

namespace FTProject
{
    // One instance per match. Coordinates are in the same 1280 x 720 field as the prototype.
    internal sealed class CourtyardGuard
    {
        internal enum Stage { Ready, Fighting, Break, Won, Lost }
        internal enum Bonus { Power, Haste, Range, Runner, Elite, Ambush, Repair }

        internal sealed class Gun
        {
            public AttackMode Type;
            public int Level = 1;
            public float Cooldown, FiredAt = -10;
            public Vector2 Aim, HitPoint;
            public int FireCount;
            public Gun Copy() => (Gun)MemberwiseClone();
            public int Strength => 1 << (Level - 1);
            public int Refund => 25 * Strength;
            public int SlowPercent => 20 + Level * 15;
            public float BaseDamage => Damage[Type.Slot()] * Strength;
        }
        internal sealed class Enemy
        {
            public int Type;
            public Vector2 P, Last, Velocity;
            public float Hp, Max, Speed, Goal, TurnAt, Side, DodgeEnd, ReactAt, Slow, SlowEnd, Distance;
            public bool Visible => Hp > 0 && P.x <= 1280;
            public float Mobility => (float)CombatRules.SlowMultiplier(Slow);
            public float WalkSpeed => Speed * Mobility;
            public float Inside(float y) => Mathf.Clamp(y, Type == 3 ? 181 : Type == 2 ? 156 : 150, 550);
        }
        internal sealed class Shot
        {
            public AttackMode Type;
            public Enemy Target;
            public int Grade;
            public Vector2 Origin, Aim, Velocity;
            public float Age, Duration, Damage;
            public Vector2 Position => Type == AttackMode.Gatling ? Origin + Age * Velocity :
                Vector2.Lerp(Origin, Type == AttackMode.Missile ? Target.P : Aim, Age / Duration)
                - Vector2.up * ((Type == AttackMode.Mortar ? 96 : 26) * Mathf.Sin(Mathf.PI * Age / Duration));
        }
        struct Arrival { public int Type, Area; public float Time; }

        static readonly int[,] Counts = {
            {12,0,0,0},{10,6,0,0},{18,0,0,0},{12,8,0,0},{15,0,1,0},
            {24,0,0,0},{6,12,2,0},{20,8,0,0},{16,12,2,0},{16,8,0,1}
        };
        static readonly float[] Span = {14.24f,15,14.22f,16.96f,15,16.33f,17.96f,17.48f,18.96f,17.96f};
        static readonly int[] Health = {55,85,122,150,183,220,250,276,314,346};
        static readonly float[] HealthScale = {1,.82f,4.25f,11.8f};
        static readonly float[] Pace = {75,119,56,44};
        static readonly int[] Breach = {600,600,1200,6000};
        static readonly float[] Evade = {158,226,110,74};
        static readonly float[] Recovery = {3.6f,2.2f,4.2f,5.5f};
        static readonly float[] Reaction = {.08f,.045f,.11f,.14f};
        static readonly float[] HitRadius = {25,23,30,36};
        static readonly int[] Slots = {5,3,7,1,9,4,2,6,0,8};
        static readonly float[] Reach = {250,365,275,260,220,430};
        static readonly float[] Delay = {.28f,1,.25f,1.3f,.22f,1.65f};
        static readonly float[] Damage = {7,24,0,39,5.8f,31};
        const float Step = (float)BattleClock.StepSeconds;
        internal const float Wall = 353;
        public const int Price = 50, MaxHp = 6000, KillGold = 2, WaveGold = 50;
        public const float RangeX = 2.1f, RangeY = 1.22f;
        public const float Blind = 188, Blast = 121, BlastY = Blast * .72f;

        public readonly Gun[] Board = new Gun[10];
        public readonly List<Enemy> Enemies = new List<Enemy>(30);
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly int[] Buffs = new int[7];
        public readonly Bonus[] Choices = new Bonus[2];
        public Stage Phase { get; private set; }
        public int Hp { get; private set; } = MaxHp;
        public int Gold { get; private set; } = 200;
        public int Paid { get; private set; }
        public int Wave { get; private set; }
        public int Spawned { get; private set; }
        public int Kills { get; private set; }
        public int Merges { get; private set; }
        readonly BattleClock battleClock = new BattleClock(2);
        public int Speed => battleClock.Speed;
        public int LastMerge { get; private set; }
        public int LastBreach { get; private set; }
        public int ClearedKills { get; private set; }
        public int ClearedIncome => ClearedKills * KillGold + WaveGold;
        public bool Choosing { get; private set; }
        public bool Paused { get; private set; }
        public bool Gift { get; private set; }
        public float Clock { get; private set; }
        public float Gap { get; private set; }
        public bool Finished => Phase == Stage.Lost || Phase == Stage.Won;
        // 手动暂停只冻结时间。选增益期间必须先完成选择，不能再次合并。
        public bool CanEdit => !closed && !Choosing && !Finished;
        public bool Locked => !CanEdit || Paused;
        public int Total => arrivals.Count;
        public bool Full => Array.IndexOf(Board, null) < 0;
        public Action<SoundCue> Sound;
        public Action<Shot> Detonated;
        public Action<int, bool> Placed;
        public Action<Enemy, int, bool> Impact;
        int killsAtStart;
        bool closed;
        readonly List<Arrival> arrivals = new List<Arrival>(30);
        readonly System.Random random = new System.Random();
        AttackMode first, second;
        float elapsed;

        public CourtyardGuard() { Schedule(); }
        float R() => (float)random.NextDouble();
        public static Vector2 Position(int index) => new Vector2(91 + index % 2 * 133, 150 + index / 2 * 98);
        public int Count(int type) => Counts[Wave,type];
        public float Range(Gun gun) => Reach[gun.Type.Slot()] * (1 + .05f * Buffs[(int)Bonus.Range]);
        internal const float FlameCosine = .82f;
        public float FlameReach(Gun gun)
        {
            var d = gun.Aim;
            var world = new Vector2(d.x * DefenseLayout.X, d.y * DefenseLayout.Z);
            return world.magnitude * Range(gun) / Mathf.Max(.0001f, Distance(d));
        }

        static float Distance(Vector2 d) => new Vector2(d.x/RangeX, d.y/RangeY).magnitude;

        void Schedule()
        {
            arrivals.Clear();
            Spawned = 0;
            var types = new List<int>(30);
            int slow = Count(0), fast = Count(1), elite = Count(2);
            for (int i=0; i<slow; i++) types.Add(0);
            for (int i=0; i<fast; i++) types.Insert((int)((i+.65f)*(slow+fast)/fast),1);
            for (int i=0; i<elite; i++) types.Insert((i+1)*types.Count/(elite+1),2);
            if (Count(3)>0) types.Insert(12,3);
            // Normalize variable gaps to the wave budget. Each entry samples its area independently.
            float weight = 0;
            for (int i=0; i<types.Count; i++)
            {
                if (i>0) weight += .08f + Mathf.Pow(R(),1.5f);
                arrivals.Add(new Arrival {Type=types[i], Area=random.Next(5), Time=weight});
            }
            float extra = Span[Wave] - .18f*(types.Count-1);
            for (int i=0; i<types.Count; i++)
            {
                var a=arrivals[i];
                a.Time=.18f*i+extra*a.Time/weight;
                arrivals[i]=a;
            }
        }

        bool Valid(int slot) => slot >= 0 && slot < Board.Length;
        public bool Pair(int a,int b)
        {
            if (!Valid(a) || !Valid(b) || a==b || Board[a]==null || Board[b]==null) return false;
            return Board[a].Type==Board[b].Type && Board[a].Level==Board[b].Level && Board[a].Level < TowerRoster.MaxGrade;
        }
        public bool Match(int i)
        {
            for (int j=0; j<Board.Length; j++) if (Pair(i,j)) return true;
            return false;
        }
        public bool CanRecycle
        {
            get
            {
                if (!Full) return false;
                for (int i=0; i<Board.Length; i++) if (Match(i)) return false;
                return true;
            }
        }
        int Free()
        {
            foreach (int i in Slots) if (Board[i]==null) return i;
            return -1;
        }
        void GiveGift()
        {
            if (!Gift || Full) return;
            int slot = Free();
            Board[slot] = new Gun {Type=TowerRoster.At(random.Next(TowerRoster.Count))};
            Gift = false;
            Placed?.Invoke(slot, true);
        }
        public void Summon(int selected)
        {
            if (!CanEdit || Full || Gold<Price) return;
            int slot = Valid(selected) && Board[selected]==null ? selected : Free();
            AttackMode type;
            if (Paid==0) first=type=random.Next(3)==2 ? AttackMode.Tesla : TowerRoster.At(random.Next(2));
            else if (Paid==1) second=type=random.Next(2)==0 ? AttackMode.Flame : AttackMode.Mortar;
            else if (Paid==2) type=random.Next(2)==0 ? first : second;
            else type=TowerRoster.At(random.Next(TowerRoster.Count));
            Board[slot]=new Gun {Type=type};
            Gold-=Price;
            if (++Paid%5==0) Gift=true;
            Placed?.Invoke(slot, false);
            GiveGift();
            Sound?.Invoke(SoundCue.TowerBuild);
        }
        public void Recycle(int slot)
        {
            if (!CanEdit || !Valid(slot) || !CanRecycle) return;
            Gold+=Board[slot].Refund;
            Board[slot]=null;
            GiveGift();
            Sound?.Invoke(SoundCue.TowerSell);
        }
        public void Move(int from,int to)
        {
            if (!CanEdit || !Valid(from) || !Valid(to) || from==to || Board[from]==null) return;
            Gun a=Board[from], b=Board[to];
            if (!Pair(from,to))
            {
                Board[to]=a;
                Board[from]=b;
                return;
            }
            Board[from]=null;
            b.Level++;
            b.Cooldown=Mathf.Min(a.Cooldown,b.Cooldown);
            Merges++;
            LastMerge=to;
            GiveGift();
            battleClock.ClearPendingSteps();
            Choosing=true;
            var pool=new List<Bonus>(4);
            if (Remains(1)) pool.Add(Bonus.Runner);
            if (Remains(2) || Remains(3)) pool.Add(Bonus.Elite);
            if (Array.Exists(Board,t=>t!=null && t.Type==AttackMode.Glue)) pool.Add(Bonus.Ambush);
            if (Hp<MaxHp) pool.Add(Bonus.Repair);
            Choices[0]=(Bonus)random.Next(3);
            Choices[1]=pool.Count > 0 ? pool[random.Next(pool.Count)]
                : (Bonus)(((int)Choices[0] + 1 + random.Next(2)) % 3);
            Sound?.Invoke(SoundCue.TowerUpgrade);
        }
        // A situational bonus must have a live, queued or future target.
        bool Remains(int type)
        {
            foreach (var e in Enemies) if (e.Hp > 0 && e.Type == type) return true;
            for (int i = Spawned; i < Total; i++) if (arrivals[i].Type == type) return true;
            for (int wave = Wave + 1; wave < Counts.GetLength(0); wave++)
                if (Counts[wave,type] > 0) return true;
            return false;
        }
        public void Choose(int i)
        {
            if (closed || !Choosing || Finished || i < 0 || i >= Choices.Length) return;
            var bonus=Choices[i];
            Buffs[(int)bonus]++;
            if (bonus==Bonus.Repair) Hp=Math.Min(MaxHp,Hp+600);
            Choosing=false;
            Sound?.Invoke(SoundCue.RoundClear);
        }
        public void SetPaused(bool pause)
        {
            if (closed || Choosing || Finished) return;
            Paused = pause;
            battleClock.ClearPendingSteps();
        }
        public void ChangeSpeed()
        {
            if (Locked) return;
            battleClock.CycleSpeed();
            Sound?.Invoke(SoundCue.SpeedChange);
        }
        public void Close()
        {
            closed = true;
            Sound = null;
            Detonated = null;
            Placed = null;
            Impact = null;
            Paused = Choosing = false;
            battleClock.Reset();
            Clock = Gap = elapsed = 0;
            Enemies.Clear();
            Shots.Clear();
            arrivals.Clear();
            Array.Clear(Board, 0, Board.Length);
        }
        // Capture only a pre-wave state. No live enemy/shot references or
        // pending time can carry over from the abandoned timeline.
        sealed class Boundary
        {
            public Gun[] board;
            public int[] buffs;
            public Arrival[] arrivals;
            public int hp, gold, paid, kills, merges;
            public AttackMode first, second;
            public bool gift;
        }
        readonly Boundary[] history = new Boundary[10];
        public bool CanRewind(int wave) => !Choosing && !Finished && wave >= 0 && wave <= Wave && history[wave] != null;
        public void Rewind(int wave)
        {
            if (!CanRewind(wave)) return;
            var b = history[wave];
            Enemies.Clear();
            Shots.Clear();
            arrivals.Clear();
            arrivals.AddRange(b.arrivals);
            for (int i = 0; i < Board.Length; i++) Board[i] = b.board[i]?.Copy();
            b.buffs.CopyTo(Buffs, 0);
            Hp = b.hp; Gold = b.gold; Paid = b.paid; Kills = b.kills; Merges = b.merges;
            first = b.first; second = b.second; Gift = b.gift;
            Wave = wave;
            Spawned = ClearedKills = 0;
            Phase = Stage.Ready;
            Clock = elapsed = Gap = 0;
            battleClock.ClearPendingSteps();
            Array.Clear(history, wave + 1, history.Length - wave - 1);
        }
        float PowerScale => 1 + .05f * Buffs[(int)Bonus.Power];
        public float Attack(Gun gun) => gun.BaseDamage * PowerScale;
        public float Interval(Gun gun) => Delay[gun.Type.Slot()] / (1 + .05f * Buffs[(int)Bonus.Haste]);

        public void StartWave()
        {
            if (Locked || Phase==Stage.Fighting || !Array.Exists(Board,g=>g!=null)) return;
            history[Wave] = new Boundary
            {
                board = Array.ConvertAll(Board, g => g?.Copy()), buffs = (int[])Buffs.Clone(),
                arrivals = arrivals.ToArray(), hp = Hp, gold = Gold, paid = Paid, kills = Kills,
                merges = Merges, first = first, second = second, gift = Gift
            };
            killsAtStart=Kills;
            Phase=Stage.Fighting;
            Sound?.Invoke(SoundCue.RoundStart);
            Gap = elapsed = 0;
            battleClock.ClearPendingSteps();
        }
        public void Advance(float dt)
        {
            if (Locked) return;
            if (Phase==Stage.Break)
            {
                Gap-=dt;
                if (Gap<=0) StartWave();
                return;
            }
            if (Phase!=Stage.Fighting) return;
            int steps = battleClock.ConsumeFrame(Mathf.Min(.15f, dt));
            for (int i = 0; i < steps && Phase == Stage.Fighting; ++i) Tick();
        }

        void Spawn(Arrival a)
        {
            var e=new Enemy {Type=a.Type,Speed=Pace[a.Type]};
            e.Hp=e.Max=Mathf.Round(Health[Wave]*HealthScale[a.Type]);
            float top=e.Inside(150+80*a.Area), bottom=230+80*a.Area, best=-1;
            for (int i=0;i<6;i++)
            {
                float y=Mathf.Lerp(top,bottom,R()), gap=float.MaxValue;
                foreach (var other in Enemies)
                    if (other.P.x>1216) gap=Mathf.Min(gap,Mathf.Abs(y-other.P.y));
                if (gap>best) { best=gap; e.Goal=y; }
                if (gap>=60) break;
            }
            e.P=new Vector2(1344,e.Goal);
            e.Velocity=Vector2.left*e.Speed;
            Enemies.Add(e);
        }

        static readonly AttackArea BlastArea = new AttackArea(1, 0, Blast, BlastY);
        static bool InBlast(Vector2 delta) => BlastArea.Contains(delta.x, delta.y);

        static float Contact(Vector2 delta,Vector2 velocity,float radius,float limit)
        {
            float c=delta.sqrMagnitude-radius*radius;
            if (c<=0) return 0;
            float b=Vector2.Dot(delta,velocity), a=velocity.sqrMagnitude;
            float d=b*b-a*c;
            if (b>=0 || d<0 || a==0) return float.PositiveInfinity;
            float t=(-b-Mathf.Sqrt(d))/a;
            return t<=limit?t:float.PositiveInfinity;
        }
        void Dodge(Enemy e)
        {
            if (e.ReactAt>Clock) return;
            Shot danger=null;
            float soonest=.57f;
            foreach (var s in Shots)
            {
                if (s.Type==AttackMode.Missile || s.Age<Reaction[e.Type]) continue;
                float t=s.Duration-s.Age;
                if (s.Type==AttackMode.Gatling)
                    t=Contact(e.P-s.Position,e.Velocity-s.Velocity,HitRadius[e.Type],t);
                else if (!InBlast(e.P+e.Velocity*t-s.Aim)) continue;
                if (t<.075f || t>=soonest || e.P.x+e.Velocity.x*t<=Wall) continue;
                soonest=t;
                danger=s;
            }
            if (danger==null) return;
            float span=Mathf.Min(.52f,soonest+.06f);
            float Clearance(float side)
            {
                float y=e.Inside(e.P.y+side*Evade[e.Type]*e.Mobility*Mathf.Min(span,soonest));
                var p=new Vector2(e.P.x-.68f*e.WalkSpeed*soonest,y);
                float score=danger.Type==AttackMode.Mortar ? Mathf.Abs(y-danger.Aim.y) :
                    Mathf.Abs(Vector2.Dot(p-danger.Position,Vector2.Perpendicular(danger.Velocity.normalized)));
                foreach (var other in Enemies)
                    if (other!=e && other.Visible)
                        score-=.6f*Mathf.Max(0,63-Vector2.Distance(p,other.P+other.Velocity*soonest));
                return score;
            }
            e.Side=Clearance(-1)>Clearance(1)?-1:1;
            e.DodgeEnd=e.TurnAt=Clock+span;
            e.ReactAt=Clock+Recovery[e.Type];
        }
        void Walk(Enemy e)
        {
            e.Last=e.P;
            if (e.SlowEnd<=Clock) e.Slow=0;
            if (!e.Visible) { e.P+=Step*e.Velocity; return; }
            Dodge(e);
            bool sidestep=e.DodgeEnd>Clock;
            if (!sidestep && e.TurnAt<=Clock)
            {
                float side=e.P.y<e.Inside(0)+40?1:e.P.y>510?-1:R()<.5f?-1:1;
                e.Goal=e.Inside(e.P.y+side*(55+R()*110));
                e.TurnAt=Clock+1.35f+R()*1.25f;
            }
            float separation=0;
            foreach (Enemy q in Enemies)
            {
                if (q==e || !q.Visible || Mathf.Abs(e.P.x-q.P.x)>96) continue;
                Vector2 d=e.P-q.P;
                d.x*=.8f;
                separation+=Mathf.Sign(d.y)*Mathf.Max(0,1-d.magnitude/76);
            }
            float v=e.WalkSpeed;
            float steer=Mathf.Clamp((e.Goal-e.P.y)*1.1f,-v*.63f,v*.63f)+separation*v*1.45f;
            float desired=sidestep ? e.Side*Evade[e.Type]*e.Mobility : Mathf.Clamp(steer,-v*.92f,v*.92f);
            float vertical=Mathf.Lerp(e.Velocity.y,desired,1-Mathf.Exp(-Step*(sidestep?27:7)));
            e.P.y=e.Inside(e.P.y+vertical*Step);
            e.Velocity.y=(e.P.y-e.Last.y)/Step;
            e.Velocity.x=sidestep ? -.68f*v : -Mathf.Max(.76f*v,v-.14f*Mathf.Abs(e.Velocity.y));
            e.P.x+=e.Velocity.x*Step;
            if (e.P.x>Wall) return;
            e.Hp=0;
            LastBreach=e.Type;
            Hp=Math.Max(0,Hp-Breach[e.Type]);
            Impact?.Invoke(e,Breach[e.Type],true);
            if (Hp==0) End(false);
        }
        void Hit(Enemy e,float damage)
        {
            if (!e.Visible) return;
            int extra=e.Type==0?0:Buffs[(int)(e.Type==1 ? Bonus.Runner : Bonus.Elite)];
            if (e.Slow>0) extra+=Buffs[(int)Bonus.Ambush];
            float amount=damage*(PowerScale+.15f*extra);
            var hit = new DamageResult(e.Hp, amount);
            e.Hp = (float)hit.Remaining;
            if (hit.Killed) { Kills++; Gold+=KillGold; }
            Impact?.Invoke(e,Mathf.RoundToInt(amount),false);
        }
        void Fire(Gun gun,int index)
        {
            gun.Cooldown-=Step;
            if (gun.Cooldown>0) return;
            AttackMode kind=gun.Type;
            Vector2 origin=Position(index);
            float range=Range(gun);
            var area = new AttackArea(range, kind == AttackMode.Mortar ? Blind : 0, RangeX, RangeY);
            var scan = new TargetScan();
            Enemy target = null;
            foreach (var candidate in Enemies)
            {
                if (!candidate.Visible) continue;
                var delta = candidate.P - origin;
                if (!area.Contains(delta.x, delta.y)) continue;
                if (scan.Consider(kind == AttackMode.Tesla && candidate.Type >= 2, -candidate.P.x)) target = candidate;
            }
            if (target == null) return;
            float damage = gun.BaseDamage;
            gun.Cooldown=Interval(gun);
            Sound?.Invoke(BattleSounds.Fire(kind));
            Vector2 d=target.P-origin;
            gun.FiredAt=Clock;
            gun.FireCount++;
            gun.HitPoint=target.P;
            gun.Aim=d;
            if (kind.HasFlight() || kind == AttackMode.Gatling)
            {
                var shot=new Shot {Type=kind,Grade=gun.Level,Origin=origin,Target=target,Damage=damage};
                if (kind==AttackMode.Missile) shot.Duration=d.magnitude/670;
                else if (kind==AttackMode.Mortar)
                {
                    shot.Duration=.62f;
                    shot.Aim=target.P+target.Velocity*shot.Duration;
                    shot.Aim.x=Mathf.Max(Wall,shot.Aim.x);
                    shot.Aim.y=target.Inside(shot.Aim.y);
                }
                else
                {
                    float time=d.magnitude/1330;
                    for (int i=0;i<3;i++)
                    {
                        Vector2 aim=target.P+target.Velocity*time;
                        aim.x=Mathf.Max(Wall,aim.x);
                        aim.y=target.Inside(aim.y);
                        shot.Velocity=(aim-origin).normalized*1330;
                        time=(aim-origin).magnitude/1330;
                    }
                    shot.Duration=Mathf.Min(range/Distance(shot.Velocity),(1280-origin.x)/shot.Velocity.x);
                }
                if (kind==AttackMode.Gatling) gun.Aim=shot.Velocity;
                if (kind==AttackMode.Mortar) { gun.Aim=shot.Aim-origin; gun.HitPoint=shot.Aim; }
                Shots.Add(shot);
                return;
            }
            if (kind==AttackMode.Glue)
            {
                target.Slow=Mathf.Max(target.Slow,gun.SlowPercent / 100f);
                target.SlowEnd=Clock+.44f;
            }
            else if (kind==AttackMode.Flame)
            {
                var cone = new AttackArea(range, d.x, d.y, FlameCosine, RangeX, RangeY);
                foreach (var q in Enemies)
                {
                    var delta = q.P - origin;
                    if (q.Visible && cone.Contains(delta.x, delta.y)) Hit(q, damage);
                }
            }
            else Hit(target,damage);
        }
        bool Resolve(Shot s)
        {
            if (s.Type==AttackMode.Gatling)
            {
                float first=float.PositiveInfinity;
                Enemy victim=null;
                foreach (var e in Enemies)
                {
                    if (!e.Visible) continue;
                    float t=Contact(e.Last-s.Position,e.Velocity-s.Velocity,HitRadius[e.Type],
                        Mathf.Min(Step,s.Duration-s.Age));
                    if (t>=first || e.Last.x+e.Velocity.x*t>1280) continue;
                    victim=e;
                    first=t;
                }
                if (victim!=null) { Hit(victim,s.Damage); return true; }
                s.Age+=Step;
                return s.Age>=s.Duration;
            }
            if (s.Type==AttackMode.Missile && !s.Target.Visible) return true;
            s.Age+=Step;
            if (s.Age<s.Duration) return false;
            if (s.Type==AttackMode.Missile) Hit(s.Target,s.Damage);
            else foreach (var e in Enemies) if (e.Visible && InBlast(e.P-s.Aim)) Hit(e,s.Damage);
            Detonated?.Invoke(s);
            return true;
        }
        void End(bool won)
        {
            if (Finished) return;
            Phase=won ? Stage.Won : Stage.Lost;
            battleClock.Reset();
            Shots.Clear();
            Sound?.Invoke(won ? SoundCue.Victory : SoundCue.Defeat);
        }
        void Tick()
        {
            Clock+=Step;
            elapsed+=Step;
            while (Spawned<Total && arrivals[Spawned].Time<=elapsed) Spawn(arrivals[Spawned++]);
            foreach (Enemy e in Enemies)
            {
                Walk(e);
                e.Distance += Vector2.Distance(e.Last, e.P);
                if (Finished) return;
            }
            for (int i=Shots.Count-1;i>=0;i--) if (Resolve(Shots[i])) Shots.RemoveAt(i);
            for (int i=0;i<Board.Length;i++) if (Board[i]!=null) Fire(Board[i],i);
            Enemies.RemoveAll(e=>e.Hp<=0);
            if (Spawned<Total || Enemies.Count>0) return;
            if (Wave==Span.Length-1) { End(true); return; }
            Shots.Clear();
            foreach (var gun in Board)
            {
                if (gun == null) continue;
                gun.Cooldown = 0;
                gun.FiredAt = -10;
            }
            ClearedKills=Kills-killsAtStart;
            Gold+=WaveGold;
            Phase=Stage.Break;
            Wave++;
            battleClock.ClearPendingSteps();
            Gap=5;
            Schedule();
            Sound?.Invoke(SoundCue.RoundClear);
        }
    }
}
