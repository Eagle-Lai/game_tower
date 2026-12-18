using UnityEngine;

namespace FTProject
{
    // The guard simulation uses its own distances. Picking, shots and actors all
    // use this one transform between simulation coordinates and the XZ floor.
    internal static class DefenseLayout
    {
        internal const int Rows = 7, Cols = 13;
        internal const float X = .01f, Z = .014f;
        internal static Vector3 World(Vector2 p, float height = 0) =>
            new Vector3((p.x - 640) * X, height, (350 - p.y) * Z);
        internal static Vector3 Slot(int index) => World(CourtyardGuard.Position(index), .062f);
        internal static int Pick(Camera camera, Vector2 pixel)
        {
            if (!BattleProjection.Pick(camera, pixel, true, out var point)) return -1;
            for (int i = 0; i < 10; i++)
            {
                var slot = Slot(i);
                if (Mathf.Abs(point.x - slot.x) < .64f && Mathf.Abs(point.y - slot.z) < .68f) return i;
            }
            return -1;
        }
    }

    internal sealed partial class BattleGarden
    {
        void BuildGuardWall()
        {
            float x = DefenseLayout.World(new Vector2(CourtyardGuard.Wall, 0)).x - .28f;
            for (int i = 0; i < 5; i++)
            {
                float z = DefenseLayout.Slot(i * 2).z;
                Put("GardenWall", x, z, .48f, 90, length:1.43f);
                Shadow(x, z, .31f, .85f, .6f);
                Put("Pavers", halfWidth - .18f, z, .86f, 90);
                for (int side = -1; side <= 1; side += 2)
                {
                    var p = new Vector3(halfWidth - .45f, .03f, z);
                    signs.Stripe(p, p + new Vector3(.28f, 0, .15f * side), .055f, BattleStage.Gold);
                }
            }
            for (int i = 0; i < 10; i++)
            {
                var slot = DefenseLayout.Slot(i);
                signs.Box(slot, 1.14f, 1.19f, .066f, new Color32(66,88,73,255));
                signs.Rect(slot + Vector3.up * .004f, 1.06f, 1.11f, new Color32(213,191,144,255));
            }
        }
    }

    public sealed partial class BattleStage
    {
        internal BattleMesh ModeEffects => _fx;
        internal Transform Units => _units;

        internal void GuardRing(Vector3 center, float rx, float rz, Color color)
        {
            center.y = .103f;
            Vector3 At(int i)
            {
                float a = i * Mathf.PI / 40;
                return center + new Vector3(Mathf.Cos(a) * rx * DefenseLayout.X, 0, Mathf.Sin(a) * rz * DefenseLayout.Z);
            }
            for (int i = 0; i < 80; i++) _fx.Stripe(At(i), At(i+1), .036f, color);
        }

        internal void DrawGuardEffects(CourtyardGuard game, AOT.BattleActor[] towers)
        {
            Vector3 Muzzle(Vector2 from)
            {
                for (int i = 0; i < towers.Length; i++)
                    if (towers[i] != null && CourtyardGuard.Position(i) == from)
                        return towers[i].View.Muzzle;
                return DefenseLayout.World(from, .63f);
            }
            foreach (var shot in game.Shots)
            {
                var origin = Muzzle(shot.Origin);
                if (shot.Type == AttackMode.Gatling)
                {
                    var tip = DefenseLayout.World(shot.Position, .47f);
                    var tail = DefenseLayout.World(shot.Position - shot.Velocity * Mathf.Min(.035f, shot.Age), .47f);
                    if (shot.Age < .035f) tail = origin;
                    _fx.Stripe(tail, tip, .045f, Gold);
                    Ribbon(tail, tip, .016f, .08f, Orange, .86f);
                    continue;
                }
                bool mortar = shot.Type == AttackMode.Mortar;
                float progress = Mathf.Clamp01(shot.Age / shot.Duration);
                var target = DefenseLayout.World(mortar ? shot.Aim : shot.Target.P, mortar ? .04f : .45f);
                if (mortar)
                {
                    Shell(origin, target, progress, shot.Grade, 0, true);
                    GuardRing(target, CourtyardGuard.Blast, CourtyardGuard.BlastY, Danger);
                    GuardRing(target, CourtyardGuard.Blast * progress, CourtyardGuard.BlastY * progress, Gold);
                }
                else
                {
                    // The guard missile follows a fixed duration even when its target dodges.
                    float angle = progress * Mathf.PI;
                    var point = Vector3.Lerp(origin, target, progress) + Vector3.up * (.51f * Mathf.Sin(angle));
                    var tangent = target - origin + Vector3.up * (.51f * Mathf.PI * Mathf.Cos(angle));
                    DrawMissile(point, tangent.normalized, target, progress, shot.Grade, true);
                }
            }
        }
    }
}
