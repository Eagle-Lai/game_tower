using UnityEngine;

namespace FTProject
{
    /// <summary>Only the presentation crosses the logical XY / rendered XZ boundary.</summary>
    public static class BattleProjection
    {
        public const float DefaultPitch = 45f;
        public const float MinPitch = 35f;
        public const float MaxPitch = 80f;
        public static float Pitch => CameraController.Instance
            ? CameraController.Instance.BattlePitch : DefaultPitch;
        public static Quaternion ViewRotation => Quaternion.Euler(Pitch, 0, 0);
        public static Vector3 ToWorld(Vector2 p, float height = 0f) => new Vector3(p.x, height, p.y);
        public static Vector2 ToLogic(Vector3 p) => new Vector2(p.x, p.z);
        public static Vector3 Anchor(Vector2 p) => BattleStage.Active ? ToWorld(p) : (Vector3)p;

        public static bool Pick(Camera camera, Vector2 screen, bool spatial, out Vector2 logic)
        {
            logic = default;
            if (!camera) return false;
            Ray ray = camera.ScreenPointToRay(screen);
            Plane floor = new Plane(spatial ? Vector3.up : Vector3.back, Vector3.zero);
            if (!floor.Raycast(ray, out float distance) || distance <= 0f) return false;
            var hit = ray.GetPoint(distance);
            logic = spatial ? ToLogic(hit) : (Vector2)hit;
            return true;
        }

        // Support points of the board, its rim, models and airborne HP bars.
        // The HUD has already converted its safe rect into viewport coordinates.
        public static Vector3 Fit(Camera camera, int rows, int cols, float cell, Vector2 center, Rect area)
            => Fit(camera, rows, cols, cell, center, area, Pitch);

        public static Vector3 Fit(Camera camera, int rows, int cols, float cell, Vector2 center, Rect area, float pitch)
        {
            camera.orthographic = true;
            var view = Quaternion.Euler(Mathf.Clamp(pitch, MinPitch, MaxPitch), 0, 0);
            camera.transform.rotation = view;
            float halfW = (.5f * cols + 1.12f) * cell;
            float z = (.5f * rows + .14f) * cell;
            float upZ = (view * Vector3.up).z;
            float upY = (view * Vector3.up).y;
            float bottom = -z * upZ - .40f * cell * upY;
            float top = Mathf.Max(z * upZ, (z - .52f * cell) * upZ + 1.78f * cell * upY);
            float half = Mathf.Max(halfW / (camera.aspect * area.width), (top - bottom) / (2 * area.height));
            camera.orthographicSize = half;
            // Leave room for the foreground at the lowest angle and maximum zoom out.
            float depth = Mathf.Max(16f, (rows + 4f) * cell, half * 4f);
            camera.nearClipPlane = .05f;
            camera.farClipPlane = depth * 3;
            var offset = new Vector3((.5f - area.center.x) * 2 * half * camera.aspect,
                (top + bottom) * .5f + (.5f - area.center.y) * 2 * half, -depth);
            return ToWorld(center) + view * offset;
        }
    }
}
