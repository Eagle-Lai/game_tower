using System;

namespace FTProject
{
    /// <summary>按外圈、近战盲区和可选的扇形裁剪目标。守城仅缩放外圈坐标。</summary>
    public readonly struct AttackArea
    {
        readonly double outerSquared, innerSquared, scaleX, scaleY;
        readonly double forwardX, forwardY, cosine;
        readonly bool directional;

        public AttackArea(double outer, double inner = 0, double scaleX = 1, double scaleY = 1)
        {
            outerSquared = outer * outer;
            innerSquared = inner * inner;
            this.scaleX = scaleX;
            this.scaleY = scaleY;
            forwardX = forwardY = cosine = 0;
            directional = false;
        }

        public AttackArea(double outer, double aimX, double aimY, double halfAngleCos, double scaleX, double scaleY)
            : this(outer, 0, scaleX, scaleY)
        {
            double length = Math.Sqrt(aimX * aimX + aimY * aimY);
            forwardX = length > 0 ? aimX / length : 0;
            forwardY = length > 0 ? aimY / length : 0;
            cosine = halfAngleCos;
            directional = true;
        }

        public static bool InRadius(double squared, double maxSquared, double minSquared = 0) =>
            squared <= maxSquared && squared >= minSquared;

        public bool Contains(double x, double y)
        {
            double d2 = x * x + y * y;
            double sx = x / scaleX, sy = y / scaleY;
            if (d2 < innerSquared || !InRadius(sx * sx + sy * sy, outerSquared)) return false;
            return !directional || x * forwardX + y * forwardY >= cosine * Math.Sqrt(d2);
        }
    }

    // 所有玩法按优先组、主评分、次评分和稳定序号依次选择。分数相同时默认保留先遇到的目标。
    public struct TargetScan
    {
        bool found, priority;
        double score, secondary;
        int order;

        public bool Consider(bool preferred, double value, double tieBreak = 0, int id = 0)
        {
            if (found)
            {
                if (preferred != priority) { if (!preferred) return false; }
                else if (value != score) { if (value < score) return false; }
                else if (tieBreak != secondary) { if (tieBreak < secondary) return false; }
                else if (id >= order) return false;
            }
            found = true;
            priority = preferred;
            score = value;
            secondary = tieBreak;
            order = id;
            return true;
        }
    }

    /// <summary>一次命中的实际扣除、剩余生命和溢出伤害。增益、暴击与击杀奖励由玩法决定。</summary>
    public readonly struct DamageResult
    {
        public readonly double Remaining, Shield, Applied, Excess;
        public bool Killed => Remaining <= 0;

        public DamageResult(double hp, double damage, double shield = 0)
        {
            double absorbed = Math.Min(shield, damage);
            Shield = shield - absorbed;
            Remaining = Math.Max(0, hp - (damage - absorbed));
            Applied = Math.Min(hp + shield, damage);
            Excess = Math.Max(0, damage - Applied);
        }
    }

    public static class CombatRules
    {
        public static double SlowMultiplier(double strongest, double limit = 1) =>
            1 - Math.Min(limit, Math.Max(0, strongest));

        public static double TravelFraction(double distance, double budget) =>
            distance <= 0 || budget >= distance ? 1 : budget / distance;

        // 追踪弹每步取目标的当前位置，抵达后只结算一次。
        public static bool Chase(ref double x, ref double y, double targetX, double targetY, double travel)
        {
            double dx = targetX - x, dy = targetY - y;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            var fraction = TravelFraction(distance, travel);
            x += dx * fraction;
            y += dy * fraction;
            return distance - travel <= .00001;
        }

        // 经典战役在长帧中可连续开火。远征和守城按固定步逐次结算。
        public static int ConsumeCadence(ref float timer, float delta, float interval)
        {
            if (delta <= 0) return 0;
            double elapsed = (double)timer + delta;
            int count = (int)Math.Floor((elapsed + .000001d) / interval);
            timer = (float)Math.Max(0d, elapsed - count * (double)interval);
            return count;
        }

        public static bool Ready(ref double cooldown, double step, bool hasTarget, bool inFlight)
        {
            cooldown -= step;
            if (!hasTarget) cooldown = Math.Max(cooldown, 0);
            if (!hasTarget || cooldown > 1e-8) return false;
            if (!inFlight) return true;
            cooldown = 0;
            return false;
        }
    }
}
