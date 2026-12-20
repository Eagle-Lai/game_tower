using UnityEngine;

namespace FTProject
{
    /// <summary>
    /// 经典战役的模拟时钟。每个渲染帧只采样一次档位和未缩放时间，
    /// 战斗、波次和战斗表现共用这一帧的步长。UI 和输入仍按真实时间运行。
    /// 暂停、切后台只阻止本时钟推进，保留玩家选定的档位。
    /// </summary>
    public static class GameClock
    {
        /// <summary>
        /// 合法档位。**只有这里定义一次**：HudView 的"循环切档"与 GameFlowManager 的
        /// "档位合法性校验"都读它，避免两处各写一份 1/2/3 而改一处漏一处。
        /// 需要"降档"（例如 ×3 帧率不达标改 ×2.5）时，只改这里一个数字即可，结构不变。
        /// </summary>
        public static readonly float[] Tiers = { 1f, 2f, 3f };

        private static float _speed = 1f;

        private static bool _paused;
        private static bool _waveRunning;
        private static float _realDelta;
        private static double _realElapsed;
        private static float _frameSpeed = 1f;
        private static float _cachedDelta;
        private static int _cachedFrame = -1;

        // 关卡计时（UI 补全 B4「最佳用时」的数据源）
        private static double _levelElapsed;
        private static double _combatElapsed;
        private static bool _combatTimerRunning;
        private static bool _background;
#if UNITY_EDITOR
        private static bool _manualSimulation;
        public static bool IsManualSimulation { get { return _manualSimulation; } }
        private sealed class ManualSimulationScope : System.IDisposable
        {
            public void Dispose() { _manualSimulation = false; DiscardFrame(); }
        }
        public static System.IDisposable BeginManualSimulation()
        {
            if (_manualSimulation) throw new System.InvalidOperationException("Manual simulation is already active");
            _manualSimulation = true; DiscardFrame();
            return new ManualSimulationScope();
        }
        public static void StepManualFrame(double unscaledDelta)
        {
            if (!_manualSimulation) throw new System.InvalidOperationException("BeginManualSimulation must be called first");
            // Preserve the requested fixed simulation step when replay divides it
            // by 3x speed; round once, at the same float DeltaTime boundary as play.
            Advance(unscaledDelta);
        }
#endif
        private static bool _levelTimerRunning;

        /// <summary>
        /// 玩家选择的战斗档位。准备期间可预选，开波后生效。
        /// 设 0 或负数会静默回落到 1 —— 0 会让整个世界无声冻结，是极难排查的状态，
        /// 宁可忽略这次非法写入。
        /// </summary>
        public static float Speed
        {
            get { return _speed; }
            set { _speed = value > 0f && !float.IsInfinity(value) ? value : 1f; }
        }

        public static bool IsPaused => _paused;
        internal static bool InBackground => _background;
        public static bool IsStopped => _paused || _background;

        // 战斗从开波开始，战绩计时从第一名敌人生成开始。波间保留选档。
        public static float ActiveSpeed => _waveRunning ? _speed : 1f;
        public static void BeginWave() { _waveRunning = true; }

        // 同一帧的真实步长独立于换档，暂停和切后台时冻结。
        public static float RealDeltaTime { get { Tick(); return _realDelta; } }
        public static double RealElapsedSeconds => _realElapsed;
        public static float AnimationSpeed => IsStopped ? 0f : !_waveRunning ? 1f :
            _levelTimerRunning ? _frameSpeed : _speed;

        public static void SetPaused(bool paused)
        {
            if (_paused == paused) return;
            _paused = paused;
            DiscardFrame();
        }

        public static void SetBackground(bool background)
        {
            if (_background == background) return;
            _background = background;
            DiscardFrame();
        }

        // 暂停、恢复和回退时都不能重复消费已经计过的这一帧。
        private static void DiscardFrame()
        {
            _cachedFrame = Time.frameCount;
            _cachedDelta = _realDelta = 0f;
            _frameSpeed = 0f;
        }

        public static float DeltaTime
        {
            get { Tick(); return _cachedDelta; }
        }

        /// <summary>
        /// 本关已进行的**游戏内时间**（秒）。进关时归零，见 <see cref="ResetLevelTimer"/>。
        /// 战斗按模拟时间记录，波间准备按真实秒数记录。
        /// </summary>
        public static float LevelElapsedSec
        {
            get { return (float)_levelElapsed; }
        }
        public static double LevelElapsedSeconds { get { return _levelElapsed; } }
        public static double CombatElapsedSeconds { get { return _combatElapsed; } }
        public static bool IsLevelTimerRunning { get { return _levelTimerRunning; } }
        public static long CombatElapsedMs { get { return LevelRunMetrics.ToMilliseconds(_combatElapsed); } }
        public static long LevelElapsedMs { get { return LevelRunMetrics.ToMilliseconds(_levelElapsed); } }

        /// <summary>开始/重开一关：归零并启动计时（GameFlowManager.InitLevel 调用）。</summary>
        public static void ResetLevelTimer()
        {
            _realElapsed = 0d;
            _levelElapsed = 0d;
            _combatElapsed = 0d;
            _levelTimerRunning = false;
            _combatTimerRunning = _waveRunning = false;
            _background = false;
        }
        public static void StartLevelTimer() { Tick(); _levelTimerRunning = true; }
        public static void SetCombatRunning(bool running)
        {
            Tick();
            _combatTimerRunning = _waveRunning = running;
        }
        public static void RestoreTimers(double combatSeconds, double levelSeconds, bool levelStarted)
        {
            _combatElapsed = combatSeconds; _levelElapsed = levelSeconds;
            _combatTimerRunning = _waveRunning = false; _levelTimerRunning = levelStarted;
            DiscardFrame();
        }

        /// <summary>停止计时（结算/退出对局时调用；停止后 LevelElapsedSec 保留最后值供结算读取）。</summary>
        public static void StopLevelTimer()
        {
            _levelTimerRunning = false;
            _combatTimerRunning = _waveRunning = false;
        }

        /// <summary>显式刷新本帧缓存值（调用时机不敏感，见类注释）。</summary>
        public static void Tick()
        {
            RefreshFrame(Time.frameCount, Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime));
        }
        // Public deterministic frame seam also lets EditMode tests verify ordering and speed.
        public static void RefreshFrame(int frame, float unscaledDeltaSeconds)
        {
#if UNITY_EDITOR
            if (_manualSimulation) return;
#endif
            if (_cachedFrame == frame) return;
            _cachedFrame = frame;
            Advance(unscaledDeltaSeconds);
        }

        private static void Advance(double unscaledSeconds)
        {
            unscaledSeconds = BattleClock.RealSeconds(unscaledSeconds, IsStopped);
            _realDelta = (float)unscaledSeconds;
            _realElapsed += unscaledSeconds;
            _frameSpeed = IsStopped ? 0f : ActiveSpeed;
            _cachedDelta = (float)(unscaledSeconds * _frameSpeed);
            if (_levelTimerRunning) _levelElapsed += _cachedDelta;
            if (_combatTimerRunning) _combatElapsed += _cachedDelta;
        }

        /// <summary>回到 ×1（GameOver / 重开 / 回选关 / 进 Loading 时必须调用）。</summary>
        public static void Reset()
        {
            _speed = 1f;
            _waveRunning = false;
            DiscardFrame();
        }

        /// <summary>是否是一个合法档位（用于校验来自 UI 的请求，防止越界值）。</summary>
        public static bool IsValidTier(float value)
        {
            for (int i = 0; i < Tiers.Length; i++)
            {
                if (Mathf.Approximately(Tiers[i], value))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>取当前档位的下一档（循环：×1→×2→×3→×1）。当前值不在档位表里时回落到第一档。</summary>
        public static float NextTier(float current)
        {
            for (int i = 0; i < Tiers.Length; i++)
            {
                if (Mathf.Approximately(Tiers[i], current))
                {
                    return Tiers[(i + 1) % Tiers.Length];
                }
            }
            return Tiers[0];
        }
    }
}
