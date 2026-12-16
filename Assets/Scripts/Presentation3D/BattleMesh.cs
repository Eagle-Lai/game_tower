using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FTProject
{
    // One draw per layer. Buffers retain capacity between updates, including transient feedback.
    internal sealed class BattleMesh
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();
        List<Vector2> shadowUV;
        List<Vector4> particleUV;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        static readonly Vector3[] circle = UnitCircle();

        public BattleMesh(Transform parent, string name, Material material, bool dynamic = false)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            mesh = new Mesh { name = name };
            if (dynamic) mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = root.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = material;
        }

        static Vector3[] UnitCircle()
        {
            var points = new Vector3[65];
            for (int i = 0; i <= 64; i++)
            {
                float angle = Mathf.PI * 2 * i / 64;
                points[i] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            }
            return points;
        }

        public void Clear()
        {
            vertices.Clear();
            colors.Clear();
            indices.Clear();
            shadowUV?.Clear();
            particleUV?.Clear();
        }

        public void Flush()
        {
            mesh.Clear(false);
            renderer.enabled = vertices.Count > 0;
            if (vertices.Count == 0) return;
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            if (shadowUV != null) mesh.SetUVs(0, shadowUV);
            if (particleUV != null) mesh.SetUVs(0, particleUV);
            mesh.SetTriangles(indices, 0);
        }

        public void Dispose()
        {
            if (Application.isPlaying) Object.Destroy(mesh);
            else Object.DestroyImmediate(mesh);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            int n = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            Color32 tint = linear ? color.linear : color;
            colors.Add(tint); colors.Add(tint); colors.Add(tint); colors.Add(tint);
            indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
            indices.Add(n); indices.Add(n + 2); indices.Add(n + 3);
        }

        // A dedicated particle batch carries the shader profile and animation phase per quad.
        public void Particle(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint, float profile, float phase,
            float v0 = 0, float v1 = 1)
        {
            if (particleUV == null) particleUV = new List<Vector4>(1024);
            Quad(a, b, c, d, tint);
            particleUV.Add(new Vector4(0, v0, profile, phase));
            particleUV.Add(new Vector4(1, v0, profile, phase));
            particleUV.Add(new Vector4(1, v1, profile, phase));
            particleUV.Add(new Vector4(0, v1, profile, phase));
        }

        public void Stripe(Vector3 a, Vector3 b, float width, Color color)
        {
            var axis = Vector3.Cross(b - a, Vector3.up);
            if (axis.sqrMagnitude < .000001f) axis = Vector3.right;
            axis = axis.normalized * (width * .5f);
            Quad(a - axis, a + axis, b + axis, b - axis, color);
        }

        public void Rect(Vector3 center, float width, float depth, Color color)
        {
            var x = Vector3.right * (width * .5f);
            var z = Vector3.forward * (depth * .5f);
            Quad(center - x - z, center - x + z, center + x + z, center + x - z, color);
        }

        public void Box(Vector3 top, float w, float depth, float h, Color color)
        {
            var x = Vector3.right * (w * .5f);
            var z = Vector3.forward * (depth * .5f);
            var down = Vector3.down * h;
            var a = top - x - z; var b = top - x + z; var c = top + x + z; var d = top + x - z;
            Quad(a, b, c, d, color);
            Color side = new Color(color.r * .57f, color.g * .59f, color.b * .61f);
            Quad(a, a + down, b + down, b, side);
            Quad(b, b + down, c + down, c, side);
            Quad(c, c + down, d + down, d, side);
            Quad(d, d + down, a + down, a, side);
        }

        // A single fan for the selected range. Only rebuilt when the selection changes.
        public void Disc(Vector3 center, float radius, Color color)
        {
            int origin = vertices.Count;
            Color32 tint = linear ? color.linear : color;
            vertices.Add(center);
            colors.Add(tint);
            for (int i = 0; i < circle.Length; ++i)
            {
                vertices.Add(center + circle[i] * radius);
                colors.Add(tint);
                if (i == 0) continue;
                indices.Add(origin);
                indices.Add(origin + i + 1);
                indices.Add(origin + i);
            }
        }

        public void Ring(Vector3 p, float radius, float width, Color color, int stride = 1, bool dashed = false)
        {
            float inner = Mathf.Max(0, radius - width);
            for (int i = 0; i < 64; i += stride)
            {
                if (dashed && (i / stride & 1) != 0) continue;
                var a = circle[i]; var b = circle[i + stride];
                Quad(p + a * inner, p + a * radius, p + b * radius, p + b * inner, color);
            }
        }

        // Dedicated shadow batches only. Soft falloff in GardenShade costs one quad per actor.
        public void Shadow(Vector3 p, float rx, float rz, float opacity)
        {
            if (shadowUV == null) shadowUV = new List<Vector2>();
            Rect(p, 2 * rx, 2 * rz, new Color(.10f, .14f, .12f, opacity));
            shadowUV.Add(new Vector2(-1, -1)); shadowUV.Add(new Vector2(-1, 1));
            shadowUV.Add(new Vector2(1, 1)); shadowUV.Add(new Vector2(1, -1));
        }
    }
}
