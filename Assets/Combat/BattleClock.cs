using System;

namespace FTProject
{
    // 每场战斗单独持有计时器。调用方在波间、暂停和退出时舍弃未执行的步数。
    public sealed class BattleClock
    {
        public const int TicksPerSecond = 60;
        public const double StepSeconds = 1d / TicksPerSecond;
        const int MaxStepsPerFrame = 120;
        readonly int maxSpeed;
        double pendingTicks;
        public int Speed { get; private set; } = 1;

        public BattleClock(int maxSpeed = 3) => this.maxSpeed = maxSpeed;
        public void CycleSpeed() => Speed = Speed == maxSpeed ? 1 : Speed + 1;

        public void Reset(int savedSpeed = 1)
        {
            Speed = Math.Max(1, Math.Min(maxSpeed, savedSpeed));
            ClearPendingSteps();
        }

        public void ClearPendingSteps() => pendingTicks = 0;

        static bool Valid(double seconds) => seconds >= 0 && !double.IsInfinity(seconds);

        public static double RealSeconds(double seconds, bool stopped) =>
            stopped || !Valid(seconds) ? 0 : seconds;

        public int ConsumeFrame(double realSeconds)
        {
            if (!Valid(realSeconds)) return 0;
            pendingTicks += realSeconds * TicksPerSecond * Speed;
            int count = (int)Math.Min(MaxStepsPerFrame, pendingTicks + 1e-9);
            pendingTicks = Math.Max(0, pendingTicks - count);
            return count;
        }
    }
}
