using System.Collections.Generic;
using AStar;
using UnityEngine;

namespace FTProject
{
    public enum TowerType { None, Gatling, Missile, Glue, Tesla, Flame, Mortar }
    public enum AttackMode { None, Gatling, Missile, Glue, Tesla, Flame, Mortar }

    public class BaseTower : MonoBehaviour
    {
        public TowerConfig Config { get; private set; }
        public CellData Cell { get; private set; }
        public bool IsBuilt { get; private set; }

        /// <summary>
        /// 这座塔**累计花了多少钱**（建造 + 历次升级）。
        ///
        /// 【为什么需要它】出售返还要以"投入"为上限。没有上限的话，2026-10-31 起的
        ///   "重进关卡免费还原阵型"就能变成"重进 → 按配置售价卖光 → 退出"的刷钱路径。
        ///   返还口径因此是 `min(配置售价, 本值) × 返还比例`（见 `TowerManager.RefundOf`）：
        ///   · 正常建的塔：投入 ≥ 售价（售价本就是累计投入的约七成）→ 返还额不变；
        ///   · 还原塔：**投入随阵型记录一并还原**（2026-11-01 起，取自
        ///     `TowerLayoutEntry.investedGold`），不再是 0 —— 否则同一座塔
        ///     "退出前卖 22、重进后卖 0"，玩家会认为返还丢了；
        ///   · 还原后又升级的塔：投入 = 存档投入 + 升级费用，返还永远不超过投入。
        /// 【为什么由 TowerManager 写】金额只应该在"扣钱/收钱"的那一处记账，
        ///   塔自己算不出来（它看不到 PlayerDataManager 的扣费结果）。
        /// </summary>
        public int InvestedGold { get; private set; }

        /// <summary>建造/升级成功后由 TowerManager 记账（还原路径传存档里的投入额，老档为 0）。</summary>
        public void SetInvestedGold(int amount)
        {
            InvestedGold = Mathf.Max(0, amount);
        }

        /// <summary>自检计数（CombatSystem 汇总，用于验证"空放为 0"）</summary>
        public int SearchCount { get; set; }
        public int FireCount { get; set; }
#if UNITY_EDITOR
        // Evidence counters never participate in combat or rating decisions.
        public double EvidenceDamage, EvidenceOverkill;
        public int EvidenceHits, EvidenceSlowApplications, EvidenceAirHits;
        public static bool EvidenceTrackReentry;
        public int EvidenceRepeatedEnemyEffects;
        private struct RangeEvidence { public bool inside; public int entry, affectedEntry; }
        private Dictionary<long, RangeEvidence> _rangeEvidence = new Dictionary<long, RangeEvidence>();
        private HashSet<long> _repeatedEvidence = new HashSet<long>();

        internal void CopyRangeEvidenceFrom(BaseTower old)
        {
            EvidenceRepeatedEnemyEffects = old.EvidenceRepeatedEnemyEffects;
            _rangeEvidence = new Dictionary<long, RangeEvidence>(old._rangeEvidence);
            _repeatedEvidence = new HashSet<long>(old._repeatedEvidence);
        }

        public void ObserveEvidenceRange(BaseEnemy enemy)
        {
            if (!enemy.IsAlive) return;
            RangeEvidence state;
            _rangeEvidence.TryGetValue(enemy.EvidenceSpawnSerial, out state);
            bool inside = InRange(enemy);
            if (inside && !state.inside) state.entry++;
            state.inside = inside;
            _rangeEvidence[enemy.EvidenceSpawnSerial] = state;
        }

        private void RecordEvidenceEffect(BaseEnemy enemy)
        {
            if (!EvidenceTrackReentry) return;
            RangeEvidence state;
            if (!_rangeEvidence.TryGetValue(enemy.EvidenceSpawnSerial, out state)) return;
            if (state.affectedEntry > 0 && state.entry > state.affectedEntry && _repeatedEvidence.Add(enemy.EvidenceSpawnSerial))
                EvidenceRepeatedEnemyEffects++;
            state.affectedEntry = state.entry;
            _rangeEvidence[enemy.EvidenceSpawnSerial] = state;
        }
#endif

        private BaseEnemy _target;
        private float _fireTimer;
        private float _searchTimer;
        private readonly List<BaseEnemy> _candidates = new List<BaseEnemy>(32);
        private Transform _barrel;
        private Transform _muzzle;
        private SpriteRenderer[] _renderers;
        private Vector2 _lastDir = Vector2.right;
        internal Vector2 Aim => _lastDir;
        internal bool IsTracking => Flight.Active || FlameTime > 0 ||
            (_target && _target.IsAlive && _target.SpawnId == _lockedSpawn);

        private const float MinRotateStep = 0.5f;

        private uint _lockedSpawn;
        private BulletConfig _bullet;
        private SpriteRenderer _marker;
        private const float SlowDurationSec = 2f;
        private const float DotDurationSec = 3f;

        // ---- 开火后坐（M4-3）----
        /// <summary>炮管后坐距离（世界单位）。要小到"几乎看不见但能感觉到"。</summary>
        private const float RecoilDistance = 0.07f;
        /// <summary>后坐回位时长（秒）</summary>
        private const float RecoilDurationSec = 0.09f;
        private float _recoilTimer;
        private Vector3 _barrelBasePos;
        private bool _barrelBaseCached;

        // ---- 开火序列帧（2026-10-17 表现改版）----
        /// <summary>
        /// 枪口焰播放器（挂在炮管下的子物体，随炮管旋转）。
        /// 仅用于二维回退。
        /// </summary>
        private TowerFireFx _muzzleFx;

        /// <summary>
        /// 炮管贴图**自身画朝哪个方向**（Unity 角度，0°=右、90°=上）。
        ///
        /// 【为什么需要这个偏移】`Atan2(y,x)` 算出的角是"0°=右"，
        /// 而旋转是作用在贴图上的 —— 两者之间差一个"贴图原生朝向"。
        /// 本工程的炮管贴图（turret_barrel_128.png）是**竖着画**的：上窄下宽、枪口朝上，
        /// 即原生朝向 90°。所以实际要转的角度 = 目标角 - 90°。
        ///
        /// 【怎么量出来的】把贴图降采样成 ASCII 图看形状：枪口（窄端）在图像顶部。
        /// 这类美术事实从代码/节点名推不出来，必须看图。
        /// 换炮管美术时若朝向不对，改这一个常数即可。
        /// </summary>
        private const float BarrelNativeAngle = 90f;

        // ------------------------------------------------------------------
        // 初始化
        // ------------------------------------------------------------------

        public void Init(TowerConfig cfg, CellData cell)
        {
            Config = cfg;
            _bullet = null;
            Flight = default;
            FlameTime = 0;
            Cell = cell;
            IsBuilt = true;
            _fireTimer = 0f;
            _searchTimer = 0f;
            _target = null;
            SearchCount = 0;
            FireCount = 0;
#if UNITY_EDITOR
            EvidenceDamage = EvidenceOverkill = 0;
            EvidenceHits = EvidenceSlowApplications = EvidenceAirHits = 0;
            EvidenceRepeatedEnemyEffects = 0; _rangeEvidence.Clear(); _repeatedEvidence.Clear();
#endif

            if (_renderers == null)
            {
                // 只做缓存（SetTint / 预览半透明要用），**不再改写 sortingOrder**：
                // 塔根节点已挂 SortingGroup，子渲染器用的是组内相对序号（0=炮座 / 1=炮管）。
                // 旧的「< Tower 就抬到 Tower」规则会把炮座与炮管压成同一层，破坏相对层次；
                // 塔的全局位置现在由根节点的组序 BoardSorting.Tower 决定。
                _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            }
            if (_barrel == null)
            {
                _barrel = transform.Find("barbette/Img_gun");
                if (_barrel == null)
                {
                    _barrel = transform.Find("Img_gun");
                }
            }
            if (_muzzle == null && _barrel != null)
            {
                _muzzle = _barrel.Find("BarrelPoint");
            }
            if (BattleStage.Active)
            {
                BattleStage.Current.Bind(this);
                return;
            }
            SetTint(Color.white);

            // 非光环塔挂枪口焰播放器（幂等：已挂则复用；光环塔不索敌不开火，不挂）
            if (_barrel != null)
            {
                _muzzleFx = TowerFireFx.AttachMuzzle(_barrel, _muzzle);
            }

        }

        public Vector2 Position
        {
            get { Vector2 p = transform.position; return p; }
        }

        /// <summary>Capture combat phases as well as the layout at an enemy-free boundary.</summary>
        public void CaptureCheckpointState(TowerSnapshot snapshot)
        {
            snapshot.runtimeStateSaved = true;
            snapshot.fireTimer = _fireTimer; snapshot.searchTimer = _searchTimer;
            snapshot.recoilTimer = _recoilTimer; snapshot.auraPulseTimer = 0;
            snapshot.lastDirection = _lastDir;
            snapshot.barrelPoseSaved = _barrel != null;
            snapshot.barrelBaseCached = _barrel != null && _barrelBaseCached;
            if (_barrel != null)
            {
                snapshot.barrelLocalPosition = _barrel.localPosition;
                snapshot.barrelLocalRotation = _barrel.localRotation;
                snapshot.barrelBasePosition = _barrelBasePos;
            }
        }

        public bool RestoreCheckpointState(TowerSnapshot snapshot)
        {
            if (snapshot == null || !snapshot.HasValidRuntimeState() || snapshot.barrelPoseSaved != (_barrel != null)) return false;
            _fireTimer = snapshot.fireTimer; _searchTimer = snapshot.searchTimer;
            _recoilTimer = snapshot.recoilTimer; Flight = default;
            _lastDir = snapshot.lastDirection; _target = null; _candidates.Clear();
            _barrelBaseCached = snapshot.barrelBaseCached; _barrelBasePos = snapshot.barrelBasePosition;
            if (_barrel != null) { _barrel.localPosition = snapshot.barrelLocalPosition; _barrel.localRotation = snapshot.barrelLocalRotation; }
            return true;
        }

        private Vector2 MuzzlePosition
        {
            get
            {
                if (_muzzle != null)
                {
                    Vector2 m = _muzzle.position;
                    return m;
                }
                return Position;
            }
        }

        // ------------------------------------------------------------------
        // 每帧（由 CombatSystem 驱动）
        // ------------------------------------------------------------------

        public void TickAttack(float dt)
        {
            if (!IsBuilt || Config == null || dt <= 0f)
            {
                return;
            }

            AdvanceShot(dt);
            FlameTime = Mathf.Max(0, FlameTime - dt);
            if (_target && (!_target.IsAlive || _target.SpawnId != _lockedSpawn || !InRange(_target)))
                ReleaseLock();
            if (Flight.Active)
            {
                _fireTimer = Mathf.Min(Config.CooldownSec, _fireTimer + dt);
                return;
            }
            if (ConsumeCadence(ref _searchTimer, dt, Config.SearchIntervalSec) > 0)
            {
                if (_target == null)
                {
                    _target = FindTarget();
                    if (_target) _lockedSpawn = _target.SpawnId;
                }
                else if (Config.PreferAir && Config.CanAttackAir && !IsFlying(_target))
                {
                    BaseEnemy air = FindAirTarget();
                    if (air != null)
                    {
                        _target = air;
                        _lockedSpawn = air.SpawnId;
                    }
                }
            }

            if (_target == null)
            {
                return;   // ★ 无目标绝不开火
            }

            // ④ 塔头转向 + 后坐回位
            RotateBarrelTowards(_target.Position, dt);
            TickRecoil(dt);

            // ⑤ 保留冷却余量；低帧率/倍速跨过多个周期时补齐有效攻击。
            //    无目标时不积攒冷却，补射途中目标死亡则重新索敌，剩余空放不储存。
            int shots = ConsumeCadence(ref _fireTimer, dt, Config.CooldownSec);
            for (int i = 0; i < shots; i++)
            {
                if (_target == null || !_target.IsAlive || !InRange(_target))
                {
                    _target = FindTarget();
                    if (_target) _lockedSpawn = _target.SpawnId;
                }
                if (_target == null)
                {
                    break;
                }
                if (i > 0 && Config.Attack == AttackMode.Flame) RotateBarrelTowards(_target.Position,dt);
                Fire(_target);
            }
        }

        /// <summary>消耗完整周期并保留余量，避免每帧舍入把表中攻速变慢。</summary>
        internal static int ConsumeCadence(ref float timer, float dt, float interval)
        {
            if (dt <= 0f) return 0;
            double elapsed = (double)timer + dt;
            // 秒级的小容差只吸收浮点误差，避免恰好到点时多等一帧。
            int count = (int)System.Math.Floor((elapsed + 0.000001d) / interval);
            timer = (float)System.Math.Max(0d, elapsed - count * (double)interval);
            return count;
        }

        // Effects use the same simulation clock as combat.
        public void TickVisual(float dt)
        {
            if (BattleStage.Active || !IsBuilt) return;
            bool glue = Config.IsGlue && _target && _target.IsAlive && _target.GlueStrength > 0;
            bool lob = Config.Attack == AttackMode.Mortar;
            if (!Flight.Active && !glue)
            {
                if (_marker) _marker.enabled = false;
                return;
            }
            if (!_marker)
            {
                var sprite = ResLoader.Instance.Load<Sprite>(RangeIndicatorView.LogicalName);
                if (!sprite) return;
                _marker = new GameObject("Target").AddComponent<SpriteRenderer>();
                _marker.transform.SetParent(transform,false);
                _marker.sprite = sprite;
                _marker.sortingLayerName = BoardSorting.LayerMain;
                _marker.sortingOrder = 20;
            }
            _marker.enabled = true;
            _marker.transform.position = glue ? _target.Position : lob ? Flight.point : Flight.position;
            _marker.color = glue ? Color.green : lob ? BattleStage.Orange : BattleStage.Gold;
            float radius = glue ? .3f : lob ? Flight.bullet.AoeRadius : .1f;
            _marker.transform.localScale = Vector3.one * (radius * Configs.Global.CellSize * 2 /
                (_marker.sprite.bounds.size.x * transform.lossyScale.x));
        }

        /// <summary>炮管贴图原生朝上（见 BarrelNativeAngle），所以本地 -Y 就是"向后"。
        /// </summary>
        private void TickRecoil(float dt)
        {
            if (_barrel == null)
            {
                return;
            }
            if (!_barrelBaseCached)
            {
                _barrelBasePos = _barrel.localPosition;
                _barrelBaseCached = true;
            }
            if (_recoilTimer <= 0f)
            {
                return;
            }

            _recoilTimer -= dt;
            if (_recoilTimer <= 0f)
            {
                _recoilTimer = 0f;
                _barrel.localPosition = _barrelBasePos;
                return;
            }
            float k = Mathf.Clamp01(_recoilTimer / RecoilDurationSec);
            Vector3 back = _barrel.localRotation * Vector3.down;
            _barrel.localPosition = _barrelBasePos + back * (RecoilDistance * k);
        }

        private bool InRange(BaseEnemy e)
        {
            float r = Config.RadiusWorld;
            float d = (e.Position - Position).sqrMagnitude;
            return d <= r * r && d >= Config.MinRadiusWorld * Config.MinRadiusWorld;
        }

        /// <summary>本怪是否飞行（Config 缺失时按地面处理，与原对空过滤口径一致）</summary>
        private static bool IsFlying(BaseEnemy e)
        {
            return e != null && e.Config != null && e.Config.IsFlying;
        }

        /// <summary>空间哈希取候选 → 精确过滤 → 按 targetMode 打分 → 对空优先分层</summary>
        private BaseEnemy FindTarget()
        {
            return SelectBest(false);
        }

        /// <summary>只挑飞行单位（用于抢断已锁定的地面目标）</summary>
        private BaseEnemy FindAirTarget()
        {
            return SelectBest(true);
        }

        /// <summary>
        /// 选敌核心。
        ///
        /// 【对空优先（2026-10-21）】飞行单位与地面单位分成两层各自打分：
        /// 只要圈内存在本塔打得到的飞行单位，就在飞行层里按 targetMode 选，
        /// 地面层彻底不参与；没有飞行单位时才回落到地面层。
        /// 分层的意义：targetMode=0 的"最靠前"是按地面路径算的，
        /// 飞行怪走直线、没有 PathProgress，混在一起比分会把飞行怪永久压在地面怪后面。
        ///
        /// 【为什么按层而不是给分数加常数】加常数要挑一个"足够大"的值，
        /// 而 PathProgress / CurrentHp / 距离的量纲各不相同，迟早会被某个极端值穿透；
        /// 两个候选变量互不干扰，也不存在溢出与比较误差。
        /// </summary>
        /// <param name="flyingOnly">true = 只考虑飞行单位（抢断检查用）</param>
        private BaseEnemy SelectBest(bool flyingOnly)
        {
            CombatSystem cs = CombatSystem.Instance;
            if (cs == null || cs.Grid == null)
            {
                return null;
            }

            SearchCount++;
            cs.AddSearchCount(1);

            _candidates.Clear();
            cs.Grid.QueryCircle(Position, Config.RadiusWorld, _candidates);
            if (_candidates.Count == 0)
            {
                return null;   // ★ 空列表直接返回，杜绝 v1.0 的 IndexOutOfRange
            }

            float radius = Config.RadiusWorld;
            return PickBestTarget(_candidates, Position, radius * radius,
                Config.TargetMode, Config.CanAttackAir, flyingOnly, Config.PreferAir, Config.MinRadiusWorld);
        }

        /// <summary>
        /// 选敌策略本体：**纯函数**（不查场景、不读全局表），EditMode 可直接验证。
        /// 规则只有两条，按顺序生效：
        ///   ① 能否攻击飞行单位（塔表 canAttackAir）→ 打不到就直接剔除；
        ///   ② 对空优先 → 有可打的飞行单位就绝不选地面，层内再按 targetMode 打分。
        /// </summary>
        internal static BaseEnemy PickBestTarget(IList<BaseEnemy> candidates, Vector2 self, float radiusSqr,
            TargetMode targetMode, bool canAttackAir, bool flyingOnly, bool preferAir = true, float minimum = 0)
        {
            if (candidates == null)
            {
                return null;
            }

            BaseEnemy bestAir = null;
            BaseEnemy bestGround = null;
            float bestAirScore = float.MinValue;
            float bestGroundScore = float.MinValue;

            for (int i = 0; i < candidates.Count; i++)
            {
                BaseEnemy e = candidates[i];
                if (e == null || !e.IsAlive)
                {
                    continue;
                }
                bool flying = IsFlying(e);
                // 对空过滤：本塔打不到飞行单位时**直接跳过**，
                // 而不是"锁一个打不到的目标然后空放"——那会让无目标开火的自检计数器爆掉。
                if (flying && !canAttackAir)
                {
                    continue;
                }
                if (flyingOnly && !flying)
                {
                    continue;
                }
                float d2 = (e.Position - self).sqrMagnitude;
                if (d2 > radiusSqr || d2 < minimum * minimum)
                {
                    continue;   // 网格查询会带出范围外元素，这里精确过滤
                }

                float score = ScoreCandidate(e, d2, targetMode);
                if (flying && preferAir)
                {
                    if (score > bestAirScore)
                    {
                        bestAirScore = score;
                        bestAir = e;
                    }
                }
                else if (score > bestGroundScore)
                {
                    bestGroundScore = score;
                    bestGround = e;
                }
            }

            // ★ 对空优先：有能打的飞行单位就不选地面
            return bestAir != null ? bestAir : bestGround;
        }

        /// <summary>按塔表 targetMode 打分（口径与改造前完全一致，只是不再跨层比较）</summary>
        private static float ScoreCandidate(BaseEnemy e, float d2, TargetMode mode)
        {
            switch (mode)
            {
                case TargetMode.Nearest:
                    return -d2;
                case TargetMode.HighestHp:
                    return e.CurrentHp;
                default:
                    return e.PathProgress;   // 最危险优先
            }
        }

        private void RotateBarrelTowards(Vector2 targetPos, float dt)
        {
            Vector2 d = targetPos - Position;
            if (d.sqrMagnitude >= 0.000001f)
            {
                _lastDir = d.normalized;
            }
            if (_barrel == null)
            {
                return;
            }
            Vector2 bd = targetPos - (Vector2)_barrel.position;
            if (bd.sqrMagnitude < 0.000001f)
            {
                return;
            }
            float targetAngle = Mathf.Atan2(bd.y, bd.x) * Mathf.Rad2Deg - BarrelNativeAngle;
            Vector3 e = _barrel.localEulerAngles;
            float cur = e.z;
            float next = Mathf.MoveTowardsAngle(cur, targetAngle, Config.RotateSpeed * dt);
            if (Mathf.Abs(Mathf.DeltaAngle(cur, next)) >= MinRotateStep)
            {
                _barrel.localEulerAngles = new Vector3(e.x, e.y, next);
            }
        }

        // 追踪导弹和迫击炮由模拟推进。表现只读取飞行位置和剩余时间。
        internal struct Shot
        {
            public BaseEnemy enemy;
            public uint spawn;
            public Vector2 point, position;
            public float remaining, damage;
            public BulletConfig bullet;
            public bool Active => bullet != null;
        }
        internal Shot Flight;
        internal float FlameTime;

        void ReleaseLock()
        {
            if (_target && Config.IsGlue && _target.SpawnId == _lockedSpawn)
                _target.SetGlue(this, 0);
            _target = null;
            FlameTime = 0;
        }

        void AdvanceShot(float dt)
        {
            if (!Flight.Active) return;
            if (Config.Attack == AttackMode.Missile)
            {
                var enemy = Flight.enemy;
                if (!enemy || !enemy.IsAlive || enemy.SpawnId != Flight.spawn)
                {
                    Flight = default;
                    return;
                }
                Flight.position = Vector2.MoveTowards(Flight.position, enemy.Position, Flight.bullet.Speed * dt);
                if (Flight.position != enemy.Position) return;
                if (BattleStage.Active) BattleStage.Current.MissileContact(enemy, Config.Level);
                HurtEnemy(enemy, Flight.damage, Flight.bullet);
                GameAudio.Play(SoundCue.NormalHit);
            }
            else
            {
                Flight.remaining -= dt;
                if (Flight.remaining > 0) return;
                float radius = Flight.bullet.AoeRadius * Configs.Global.CellSize;
                DetonateAt(Flight.point, radius, Flight.damage, Flight.bullet);
                if (BattleStage.Active) BattleStage.Current.ShellImpact(Flight.point, radius, Config.Level);
                else if (Application.isPlaying) TowerFireFx.PlayBlastAt(Flight.point);
                GameAudio.Play(SoundCue.BlastHit);
            }
            Flight = default;
        }

        private void Fire(BaseEnemy target)
        {
            if (!Config.CanFire || Flight.Active) return;
            var bullet = _bullet ?? (_bullet = Configs.GetBullet(Config.BulletId));
            if (bullet == null) return;
            var mode = Config.Attack;
            _recoilTimer = RecoilDurationSec;
            if (BattleStage.Active)
                BattleStage.Current.Fire(this, target, mode);
            switch (mode)
            {
                case AttackMode.Missile:
                case AttackMode.Mortar:
                    Flight = new Shot { enemy = target, spawn = target.SpawnId, point = target.Position,
                        position = Position, remaining = Config.FlightSeconds, damage = Config.Power, bullet = bullet };
                    break;
                case AttackMode.Glue:
                    target.SetGlue(this, Config.EffectValue);
#if UNITY_EDITOR
                    EvidenceSlowApplications++;
                    RecordEvidenceEffect(target);
#endif
                    break;
                case AttackMode.Flame:
                    FlameTime = Config.CooldownSec;
                    var radius = Config.RadiusWorld;
                    var limit = Mathf.Cos(Config.Raw.ConeDegrees * .5f * Mathf.Deg2Rad);
                    _candidates.Clear();
                    CombatSystem.Instance.Grid.QueryCircle(Position, radius, _candidates);
                    foreach (var e in _candidates)
                    {
                        if (!e || !e.IsAlive || (!Config.CanAttackAir && IsFlying(e))) continue;
                        var delta = e.Position - Position;
                        if (delta.sqrMagnitude <= radius * radius && Vector2.Dot(delta, Aim) >= limit * delta.magnitude)
                            HurtEnemy(e, Config.Power, bullet);
                    }
                    break;
                default:
                    HurtEnemy(target, Config.Power, bullet);
                    break;
            }
            GameAudio.Play(mode == AttackMode.Mortar ? SoundCue.BlastFire :
                mode == AttackMode.Glue ? SoundCue.NormalHit :
                mode == AttackMode.Tesla ? SoundCue.BlastHit : SoundCue.NormalFire);
            if (_muzzleFx && !Config.IsGlue)
                _muzzleFx.PlayMuzzle(TowerFireFx.GetMuzzleFrames(mode == AttackMode.Flame));
            FireCount++;
        }

        /// <summary>对单个敌人结算一次伤害 + 命中效果（效果语义见 ApplyHitEffect）。
        /// </summary>
        private void HurtEnemy(BaseEnemy e, float damage, BulletConfig bulletCfg)
        {
            if (e == null || !e.IsAlive)
            {
                return;
            }
            // 【2026-10-29】对空伤害倍率：只对飞行单位生效（表 TowerInfo.airDamageScale）。
            // 放在这里而不是调用点，是为了让单体命中与 AOE 落点共用同一条口径 ——
            // 将来火力塔若开放对空，不用再补一次。地面伤害不受影响。
            if (e.Config != null && e.Config.IsFlying)
            {
                damage *= Config.AirDamageScale;
            }
#if UNITY_EDITOR
            float effective = damage * (1f - e.Config.Armor);
            EvidenceDamage += Mathf.Min(e.CurrentHp, effective);
            EvidenceOverkill += Mathf.Max(0, effective - e.CurrentHp);
            EvidenceHits++;
            RecordEvidenceEffect(e);
            if (e.Config.IsFlying)
            {
                EvidenceAirHits++;
                e.NoteAirHit(Config.CanAttackAir);   // 临时诊断：统计命中飞行怪的塔是否本来就能对空
            }
#endif
            e.Hurt(damage);
            // 【2026-10-31 修双计】命中数只在 BaseEnemy.Hurt 里加一次 ——
            // 那里是所有扣血的唯一终点（塔的即时命中、DOT 每帧伤害、将来任何来源都经过它）。
            // 原先这里也加了一次，PerfProbe 的「命中」常年是真实值的两倍。
            ApplyHitEffect(e, bulletCfg.Effect,
                Config.EffectValue > 0f ? Config.EffectValue : bulletCfg.EffectValue);
        }

        /// <summary>
        /// 在落点引爆：对半径内可攻击的存活敌人造成伤害并施加效果。
        /// 范围从落点算，与落点上是否站怪无关。
        /// </summary>
        private void DetonateAt(Vector2 center, float radius, float damage, BulletConfig bulletCfg)
        {
            if (radius <= 0f)
            {
                return;
            }
            CombatSystem cs = CombatSystem.Instance;
            if (cs == null || cs.Grid == null)
            {
                return;
            }
            _candidates.Clear();
            cs.Grid.QueryCircle(center, radius, _candidates);
            float r2 = radius * radius;
            for (int i = 0; i < _candidates.Count; i++)
            {
                BaseEnemy e = _candidates[i];
                if (e == null || !e.IsAlive)
                {
                    continue;
                }
                // 命中集合与索敌使用同一对空规则，避免地面爆炸误伤贴近的飞行怪。
                if (e.Config == null || (e.Config.IsFlying && !Config.CanAttackAir))
                {
                    continue;
                }
                // 网格查询会带出范围外元素，精确过滤成圆形落点范围（与原实现一致）
                if ((e.Position - center).sqrMagnitude > r2)
                {
                    continue;
                }
                HurtEnemy(e, damage, bulletCfg);
            }
        }

        /// <summary>命中效果。时长取本类常量（SlowDurationSec / DotDurationSec）。</summary>
        private void ApplyHitEffect(BaseEnemy e, EffectType effect, float effectValue)
        {
            switch (effect)
            {
                case EffectType.Slow:
                    e.ApplySlow(effectValue, SlowDurationSec);
                    break;
                case EffectType.Dot:
                    e.ApplyDot(effectValue, DotDurationSec);
                    break;
                default:
                    break;
            }
        }

        // ------------------------------------------------------------------
        // 表现
        // ------------------------------------------------------------------

        public void SetTint(Color c)
        {
            if (_renderers == null)
            {
                return;
            }
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].color = c;
                }
            }
        }

        public void SetPreviewAlpha(float a)
        {
            if (_renderers == null)
            {
                return;
            }
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    Color c = _renderers[i].color;
                    c.a = a;
                    _renderers[i].color = c;
                }
            }
        }

        /// <summary>吸附到格子中心</summary>
        public void SnapToCell(CellData cell)
        {
            Cell = cell;
            transform.position = new Vector3(cell.Center.x, cell.Center.y, 0f);
        }

        public void MarkDestroyed()
        {
            if (BattleStage.Active) BattleStage.Current.Unbind(this);
            IsBuilt = false;
            ReleaseLock();
            Flight = default;
            // 枪口焰是挂在**炮管下**的子物体，随塔一起销毁；这里只清引用
            _muzzleFx = null;
        }
    }

    /// <summary>
    /// 防御塔管理器：建塔（含路径校验与扣费）、出售、按格查询。
    /// v1.0 的 `GetTower&lt;T&gt;() where T : new()` 对 MonoBehaviour 是反模式，已废弃。
    ///
    /// 【注意】本类不是 MonoBehaviour（继承 BaseManager），可以与本文件共存；
    /// 而 NormalTower 是 MonoBehaviour，Unity 要求它与文件名一致，故放在 NormalTower.cs。
    /// </summary>
    public class TowerManager : BaseManager<TowerManager>
    {
        public Transform TowerParent { get; private set; }

        private readonly List<BaseTower> _towers = new List<BaseTower>(64);
        /// <summary>ClearAll 的复用缓冲（避免每次切关都分配一个 List）</summary>
        private readonly List<BaseTower> _clearBuf = new List<BaseTower>(64);

        public IList<BaseTower> Towers { get { return _towers; } }

        public void SetParent(Transform parent)
        {
            TowerParent = parent;
        }

        /// <summary>
        /// 尝试在指定格建塔。
        /// 顺序：占位校验 → 临时设墙跑 A*（堵死则回滚）→ 扣费 → 实例化。
        /// 任何一步失败都完整回滚，不会出现"扣了钱又建不成"。
        /// </summary>
        public BaseTower TryBuild(int type, int level, int row, int col)
        {
            return TryBuildInternal(type, level, row, col, true, false);
        }

        /// <summary>
        /// 按快照恢复一座塔（M3-5）：与 TryBuild 走**同一套**实例化/注册流程，
        /// 唯一区别是**不扣钱**（钱已经在上次游戏时扣过了）。
        ///
        /// 【investedGold 是干什么的（2026-11-01）】
        ///   还原出来的塔虽然进场免费，但"它当年花了多少钱"必须跟着记录回来：
        ///   出售返还 = `min(售价, 投入) × 比例`，投入若一律写 0，卖塔就是 +0
        ///   —— 同一座塔在"退出前"和"重进后"能卖出的钱不一样。
        ///   调用方传存档里的 `TowerLayoutEntry.investedGold`；老存档没这个字段，
        ///   读出来是 0，行为与改动前一致。
        ///
        /// 【为什么复用 TryBuildInternal 而不是另写一份】
        /// "建塔"这件事牵扯格子占用、A* 墙标记、战斗注册、对象池取出，
        /// 复制一份出来迟早会分叉 —— 而分叉点往往在某个不常走的分支上，很难发现。
        ///
        /// 【2026-10-31 起这条路径也服务于"通关阵型免费还原"】
        ///   并因此改成**静默**（quiet=true）：还原是进关时的批量动作，
        ///   格位摆不下（地图改过）属于脏数据，不该在玩家面前连弹 N 条"该位置不可建造"。
        /// </summary>
        public BaseTower RestoreTower(int type, int level, int row, int col, int investedGold)
        {
            return TryBuildInternal(type, level, row, col, false, true, investedGold);
        }

        private BaseTower TryBuildInternal(int type, int level, int row, int col, bool charge, bool quiet,
            int investedGold = 0)
        {
            BoardView board = BoardView.Instance;
            if (board == null)
            {
                Debug.LogError("[Tower] BoardView 未初始化");
                return null;
            }

            CellData cell = board.GetCell(row, col);
            if (cell == null)
            {
                if (!quiet) Tips(Localization.Get("No Tile Here") ?? "该位置无法建造");
                return null;
            }
            if (!cell.IsBuildable)
            {
                if (!quiet) board.SetHighlight(row, col, CellHighlight.Blocked);
                if (!quiet) Tips(Localization.Get("Not Buildable Here") ?? "该位置不可建造");
                return null;
            }
            if (cell.HasTower)
            {
                if (!quiet) Tips(Localization.Get("Tower already there") ?? "该位置已有防御塔");
                return null;
            }

            TowerConfig cfg = Configs.GetTowerByTypeAndLevel(type, level);
            if (cfg == null)
            {
                return null;
            }

            // 【2026-10-22 规则调整】不再禁止"该格上正有怪物"。
            // 需求：只要建上去不会堵死路径就允许建 —— 怪物压在脚下属于玩家的正当操作
            // （补刀/围堵），落地后由本方法末尾的 RerouteEnemiesThrough 让它立刻走出去。

            AStarManager astar = AStarManager.Instance;
            Point point = astar.GetPoint(row, col);
            bool oldWall = point != null && point.IsWall;

            // ① 临时占位，校验不会把路完全堵死
            if (point != null)
            {
                point.IsWall = true;
            }
            if (!astar.IsFindPath())
            {
                if (point != null)
                {
                    point.IsWall = oldWall;
                }
                if (!quiet) board.SetHighlight(row, col, CellHighlight.Blocked);
                if (!quiet) Tips(Localization.Get("Cannot fully block the path") ?? "不能完全阻断怪物路径");
                return null;
            }

            // ② 扣费（放在路径校验之后，避免扣了钱建不成）
            //    charge=false 是"按快照恢复"路径：钱在上次游戏时已经扣过，不能再扣一次。
            if (charge && !PlayerDataManager.Instance.TrySpend(cfg.Prices))
            {
                if (point != null)
                {
                    point.IsWall = oldWall;
                }
                if (!quiet) Tips(Localization.Get("Not enough gold") ?? "金币不足");
                return null;
            }

            // ③ 实例化
            GameObject go = BattleStage.CreateTower(cfg, TowerParent);
            if (go == null)
            {
                if (point != null)
                {
                    point.IsWall = oldWall;
                }
                if (charge)
                {
                    PlayerDataManager.Instance.AddGold(cfg.Prices);   // 退还（恢复路径没扣过，自然也不用退）
                }
                if (!quiet) Tips(Localization.Get("Failed to load tower asset") ?? "防御塔资源加载失败");
                Debug.LogError("[Tower] 建塔失败：无法加载 " + cfg.ResName);
                return null;
            }

            BaseTower tower = go.GetComponent<BaseTower>();
            if (tower == null)
            {
                tower = go.AddComponent<NormalTower>();
            }
            tower.Init(cfg, cell);
            tower.SnapToCell(cell);

            // 记账：这座塔累计花了多少钱。出售返还额以它为上限，
            // 否则"免费还原的塔按配置售价卖出"就是一条刷金币的漏洞（详见 BaseTower.InvestedGold）。
            //   · charge=true（玩家真花钱）：记本次配置价，升级时由 TryUpgrade 继续累加；
            //   · charge=false（还原）：记存档带回来的投入额；老存档没有该字段，读出来是 0。
            tower.SetInvestedGold(charge ? cfg.Prices : Mathf.Max(0, investedGold));

            cell.Tower = tower;
            cell.Point = point;
            _towers.Add(tower);

            CombatSystem.Instance.RegisterTower(tower);

            // 【批量还原期间静默】一次进关可能要还原几十座塔：
            //   逐座发 BuildTowerSuccess 会让 HUD 反复退出放置态、逐座重算路径则把 A* 打满。
            //   批量结束由 EndRestoreBatch 统一补一次 RequestRefresh。
            if (_restoreBatchDepth > 0)
            {
                return tower;
            }

            if (charge && BattleStage.Active) BattleStage.Current.RaiseTower(tower, false);
            if (charge) GameAudio.Play(SoundCue.TowerBuild);
            EventDispatcher.TriggerEvent<BaseTower>(EventName.BuildTowerSuccess, tower);
            astar.RequestRefresh();      // 节流重算，敌人改道

            // 【怪物脚下建塔的收尾】建好的瞬间，正站在这一格上的怪就被墙包住了。
            // 它的路径是建塔**之前**算的，未必经过新墙的位置；而 RequestRefresh 走的是
            // "路径哈希判重"——若本次"起点→终点"主路径恰好没变（例如这只怪已被前一座塔引到支路），
            // RefreshPathEvent 不会广播，它就会沿着旧路径从塔身里穿出去。
            // 这里按"格"精确补一次改道（脚下那只 + 剩余路径会踏进这一格的），
            // 让"允许脚下建塔"这件事的行为是确定的。
            CombatSystem combat = CombatSystem.Instance;
            if (combat != null)
            {
                combat.RerouteEnemiesThrough(row, col);
            }

            return tower;
        }

        // ------------------------------------------------------------------
        // 阵型还原（2026-10-31）
        // ------------------------------------------------------------------

        /// <summary>正在批量还原阵型的嵌套层数（>0 时建塔不发事件、不逐座重算路径）。</summary>
        private int _restoreBatchDepth;

        /// <summary>进入批量还原。必须与 <see cref="EndRestoreBatch"/> 成对出现（Restore 里用 try/finally 保证）。</summary>
        public void BeginRestoreBatch()
        {
            _restoreBatchDepth++;
        }

        /// <summary>结束批量还原：整批摆完后统一请求一次路径重算（箭头与怪物改道都靠它）。</summary>
        public void EndRestoreBatch()
        {
            if (_restoreBatchDepth <= 0)
            {
                _restoreBatchDepth = 0;
                return;
            }
            _restoreBatchDepth--;
            if (_restoreBatchDepth == 0 && AStarManager.Instance != null)
            {
                AStarManager.Instance.RequestRefresh();
            }
        }

        /// <summary>
        /// 出售返还金额的**唯一口径**：`min(配置售价, 实际投入) × 返还比例`。
        ///
        /// 【为什么不是直接 cfg.SellPrice × 比例】
        ///   2026-10-31 起"重进已通关关卡"会免费还原阵型。若还原塔也能按配置售价卖出，
        ///   玩家只要通关一次，就能反复"重进 → 卖光 → 退出"刷金币。
        ///   以"实际投入"为上限后，卖塔永远不可能增殖：
        ///   · 正常塔：投入 ≥ 售价（售价本就是累计投入的约七成）→ 返还额不变；
        ///   · 还原塔：投入取自阵型记录（2026-11-01 起随 `investedGold` 一起存），
        ///     与它退出前能卖的钱完全一致，既不会变成 0、也不会放宽到满售价；
        ///   · 还原后又升级：投入 = 存档投入 + 升级费用。
        ///   上限只保证"卖不出超过投入的钱"，**不保证交易被持久化**——
        ///   后者靠"卖塔立刻落盘"（`GameFlowManager.OnTowerSold`），两件事缺一不可。
        /// 【为什么是静态方法】UI（TowerActionMenu / TowerInfoView / SellConfirmView）
        ///   与执行层（Sell）必须显示/结算同一个数字，公式只允许存在这一处。
        /// </summary>
        public static int RefundOf(BaseTower tower)
        {
            if (tower == null || tower.Config == null)
            {
                return 0;
            }
            float rate = Configs.Global != null ? Configs.Global.SellRefundRate : 1f;
            int cap = Mathf.Min(tower.Config.SellPrice, Mathf.Max(0, tower.InvestedGold));
            return Mathf.Max(0, Mathf.RoundToInt(cap * rate));
        }

        /// <summary>
        /// 升级一座已建造的塔（M2「换实例」方案）。
        ///
        /// 【为什么是"换实例"而不是"就地改数值"】
        ///   1. 塔的等级差异不止数值，还有外观（炮座/炮管贴图、后续可能加特效），
        ///      就地改数值无法换皮，"换实例"一步到位。
        ///   2. 不同塔型会挂不同子类组件（NormalTower / PowerTower / RetardTower），
        ///      AddComponent 覆盖旧组件会留下脏数据；换实例最干净。
        ///   3. 升级后等级/射程/伤害/攻速全部由新行的 TBTowerInfo 驱动，
        ///      不用在代码里维护任何"等级 → 数值"映射表。
        ///
        /// 【顺序很重要，且顺序本身就是正确性的一部分】
        ///   读旧状态 → 校验升级链 → 扣费（失败即返回，无副作用）
        ///   → **先实例化新塔**（失败则退还金币、旧塔原样保留）
        ///   → 摘旧塔的战斗注册与列表引用 → 新塔 Init + SnapToCell
        ///   → 写回格子 → 注册新塔 → 释放旧实例 → 广播事件（★ 全程不触发路径重算）
        ///
        /// 【为什么必须"先建后拆"】
        ///   如果先拆旧塔再实例化，一旦新塔资源加载失败，旧塔已经被 MarkDestroyed
        ///   并归还对象池 —— 玩家花了钱，格子上却什么都不剩。
        ///   先建后拆才能做到"失败时原样保留原塔"，与 TryBuild 的回滚风格一致。
        ///
        /// 【注册顺序】必须先 UnregisterTower(old) 再 RegisterTower(new)，
        ///   否则会出现短暂的双份 tick（同一格被两座塔各开一次火）。
        ///
        /// 【为什么不 RequestRefresh 路径】
        ///   换塔前后格子始终是"有塔"状态，地图阻挡关系没变，路径无需重算。
        ///   若重算反而会让怪物在升级瞬间抖动改道。
        /// </summary>
        public BaseTower TryUpgrade(BaseTower old)
        {
            // 【真机诊断埋点】升级请求进入执行层
            if (old != null)
            {
                Debug.Log("[Tower] TryUpgrade: " + old.name
                    + " (Lv." + (old.Config != null ? old.Config.Level : -1) + ")");
            }
            if (old == null || old.Config == null || !old.IsBuilt)
            {
                // 【真机诊断埋点】塔句柄无效（空/未建成）——"升级没反应"时先看这条
                Debug.LogWarning(string.Format("[Tower] TryUpgrade 失败：old={0} config={1} isBuilt={2}",
                    old == null ? "null" : old.name,
                    old == null || old.Config == null ? "null" : old.Config.Name,
                    old != null && old.IsBuilt));
                return null;
            }
            if (old.Config.IsMaxLevel)
            {
                // 【真机诊断埋点】满级拦截（按钮此时本应置灰，若用户仍点到这里说明按钮状态不同步）
                Debug.Log(string.Format("[Tower] TryUpgrade 失败：{0} 已是满级 Lv.{1}", old.Config.Name, old.Config.Level));
                Tips(Localization.Get("Tower is already at max level") ?? "该防御塔已满级");
                return null;
            }

            // 升级链：upgradeTo 指向"下一等级的 TBTowerInfo.id"，0 表示满级。
            // 走 Configs.GetNextLevel 而不是"type + level + 1"：口径只允许有一处。
            TowerConfig nextCfg = Configs.GetNextLevel(old.Config);
            if (nextCfg == null)
            {
                // 【真机诊断埋点】升级链断了（配置问题）——"升级没反应"时看这条
                Debug.LogWarning(string.Format("[Tower] TryUpgrade 失败：{0} Lv.{1} 找不到下一级配置（upgradeTo={2}）",
                    old.Config.Name, old.Config.Level, old.Config.UpgradeTo));
                Tips(Localization.Get("No next-level config available") ?? "该防御塔暂无可升级的下一级配置");
                return null;
            }

            CellData cell = old.Cell;
            if (cell == null)
            {
                // 【真机诊断埋点】塔不在格子上（数据不一致）
                Debug.LogWarning("[Tower] TryUpgrade 失败：塔不在格子上（cell=null）");
                Tips(Localization.Get("Tower is not on a tile, cannot upgrade") ?? "该防御塔不在格子上，无法升级");
                return null;
            }

            // ① 扣费（在一切破坏性操作之前，失败则完全无副作用）
            if (!PlayerDataManager.Instance.TrySpend(nextCfg.Prices))
            {
                // 【真机诊断埋点】金币不足（按钮置灰时本不该触发；若触发说明 HUD 状态不同步）
                Debug.Log(string.Format("[Tower] TryUpgrade 失败：金币不足（升级需要 {0}，现有 {1}）",
                    nextCfg.Prices, PlayerDataManager.Instance.Gold));
                Tips(Localization.Get("Not enough gold, upgrade needs {0}", nextCfg.Prices)
                    ?? string.Format("金币不足，升级需要 {0}", nextCfg.Prices));
                return null;
            }

            // ② **先实例化新塔**。此处失败必须做到"零损失"：
            //    金币退还、旧塔保持 IsBuilt、仍在 _towers、仍在 CombatSystem 注册、格子占用不变。
            GameObject go = BattleStage.CreateTower(nextCfg, TowerParent);
            if (go == null)
            {
                PlayerDataManager.Instance.AddGold(nextCfg.Prices);   // 退还
                Tips(Localization.Get("Upgrade failed: tower asset missing, gold refunded") ?? "升级失败：防御塔资源加载失败，已退还金币");
                Debug.LogError("[Tower] 升级失败：无法加载 " + nextCfg.ResName + "（原塔保持不变）");
                return null;
            }

            BaseTower tower = go.GetComponent<BaseTower>();
            if (tower == null)
            {
                tower = go.AddComponent<NormalTower>();
            }

            string oldResName = old.Config.ResName;

            // ③ 新塔已就位，才拆旧塔：只摘战斗注册与列表引用，**不动格子阻挡与路径**。
            //    顺序不变量：先 Unregister 旧的，再 Register 新的（避免双份 tick）。
            var pending = old.Flight;
            old.MarkDestroyed();
            _towers.Remove(old);
            CombatSystem.Instance.UnregisterTower(old);

            tower.Init(nextCfg, cell);
            tower.Flight = pending;
            // 记账：新实例继承旧塔的投入，再加上这次升级费。
            // 换实例会丢掉旧的 InvestedGold，不补这一步的话"还原塔升级后卖掉"会把本金当利润。
            tower.SetInvestedGold(old.InvestedGold + nextCfg.Prices);
#if UNITY_EDITOR
            tower.EvidenceDamage = old.EvidenceDamage; tower.EvidenceOverkill = old.EvidenceOverkill;
            tower.EvidenceHits = old.EvidenceHits; tower.EvidenceSlowApplications = old.EvidenceSlowApplications;
            tower.EvidenceAirHits = old.EvidenceAirHits;
            tower.CopyRangeEvidenceFrom(old);
#endif
            tower.SnapToCell(cell);

            cell.Tower = tower;
            _towers.Add(tower);
            CombatSystem.Instance.RegisterTower(tower);

            // ④ 释放旧实例（放在新塔注册之后：即使释放过程出问题，战斗注册也已一致）
            ResLoader.Instance.ReleaseInstance(oldResName, old.gameObject);

            // 升级后选中态要指向"新实例"，否则面板还拿着已被销毁的旧塔
            if (TowerPlacement.Instance != null)
            {
                TowerPlacement.Instance.ReselectAfterSwap(old, tower);
            }

            // 【为什么不用 BuildTowerSuccess】它的语义是"新建了一座塔"，
            // HudView 收到会退出放置态并复位按钮 —— 升级时发它会把 HUD 状态搅乱。
            if (BattleStage.Active) BattleStage.Current.RaiseTower(tower, true);
            GameAudio.Play(SoundCue.TowerUpgrade);
            EventDispatcher.TriggerEvent<BaseTower>(EventName.TowerUpgradeSuccess, tower);
            Tips(Localization.Get("Upgraded to {0} Lv.{1}", nextCfg.DisplayName, nextCfg.Level)
                ?? string.Format("已升级为 {0} Lv.{1}", nextCfg.DisplayName, nextCfg.Level));

            return tower;
        }

        /// <summary>出售：返还金币 + 释放格子 + 请求重算路径</summary>
        public bool Sell(BaseTower tower)
        {
            if (tower == null || tower.Config == null || !tower.IsBuilt)
            {
                return false;
            }
            // 返还金额的唯一口径在 RefundOf（= min(配置售价, 实际投入) × 返还比例）：
            // 结算与 UI 显示必须是同一个公式，否则"面板写 +42、到账 +0"这类错位极难排查。
            int refund = RefundOf(tower);
            string resName = tower.Config.ResName;

            if (tower.Cell != null)
            {
                tower.Cell.Tower = null;
                if (tower.Cell.Point != null)
                {
                    tower.Cell.Point.IsWall = false;
                }
            }
            tower.MarkDestroyed();
            _towers.Remove(tower);
            CombatSystem.Instance.UnregisterTower(tower);

            PlayerDataManager.Instance.AddGold(refund);
            if (BattleStage.Active) BattleStage.Current.Pulse(tower.Position, Configs.Global.CellSize * .45f, BattleStage.Gold);
            GameAudio.Play(SoundCue.TowerSell);
            EventDispatcher.TriggerEvent<BaseTower>(EventName.DestroyTower, tower);

            // 【2026-11-01】出售要立刻落盘，否则这笔交易不成立：
            //   阵型记录里带着每座塔的累计投入，不写这一笔，"卖塔 → 退出 → 重进"
            //   会让塔带着投入额原样复活 —— 玩家白卖了，反复这么干还能重复拿返还。
            // 发送点故意放在 ReleaseInstance **之前**：监听方（GameFlowManager）
            //   需要在塔对象仍有效时读取它的状态，之后再发就是一堆已销毁的假 null。
            EventDispatcher.TriggerEvent<BaseTower>(EventName.TowerSoldEvent, tower);

            ResLoader.Instance.ReleaseInstance(resName, tower.gameObject);
            AStarManager.Instance.RequestRefresh();
            Tips(Localization.Get("Tower sold, refunded {0} gold", refund)
                ?? string.Format("已出售防御塔，返还 {0} 金币", refund));
            return true;
        }

        /// <summary>
        /// 清除全部防御塔（切关 / 重开用）。**不返还金币** ——
        /// 这是关卡重置，不是玩家卖塔，返还会让"重开"变成刷钱手段。
        ///
        /// 【为什么用 CombatSystem 的快照而不是遍历 _towers】
        /// ReleaseInstance 会销毁 GameObject，可能连带触发回调；
        /// 拿一份快照再逐个清理，遍历期间就不受这些副作用影响。
        /// </summary>
        public void ClearAll()
        {
            _clearBuf.Clear();
            if (CombatSystem.Instance != null)
            {
                CombatSystem.Instance.CopyTowers(_clearBuf);
            }
            for (int i = _clearBuf.Count - 1; i >= 0; i--)
            {
                BaseTower t = _clearBuf[i];
                if (t == null)
                {
                    continue;
                }
                CellData cell = t.Cell;
                if (cell != null)
                {
                    cell.Tower = null;
                    if (cell.Point != null)
                    {
                        cell.Point.IsWall = false;
                    }
                }
                string resName = t.Config != null ? t.Config.ResName : "Tower_Normal0";
                t.MarkDestroyed();
                CombatSystem.Instance.UnregisterTower(t);
                ResLoader.Instance.ReleaseInstance(resName, t.gameObject);
            }
            _towers.Clear();
            _clearBuf.Clear();
            // 批量还原的计数也归零：万一上一次还原在中途被打断（异常/强制切关），
            // 残留的 >0 会让下一关所有建塔都"静默"（不发事件、不重算路径）。
            _restoreBatchDepth = 0;
            // 落点爆炸序列帧的池与帧缓存随关卡一起清（枪口焰随塔销毁，无需处理）
            TowerFireFx.ClearPool();
        }

        private static void Tips(string msg)
        {
            EventDispatcher.TriggerEvent<string>(EventName.ShowTipEvent, msg);
        }

        public int Count { get { return _towers.Count; } }
    }
}
