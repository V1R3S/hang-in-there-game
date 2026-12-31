using System.Collections.Generic;
using UnityEngine;

namespace Slap
{
    /// Collects round strokes and turns them into one mesh. Later strokes lie on top. Units: screen pixels.
    public class PenLines
    {
        readonly List<Vector3> v = new List<Vector3>(1200);
        readonly List<Vector4> uv = new List<Vector4>(1200);
        readonly List<Color32> col = new List<Color32>(1200);
        readonly List<int> tri = new List<int>(1800);
        public readonly Mesh mesh;
        const float K = 1f / Art.PxPerUnit;
        public static readonly Color32 Ink = new Color32(0, 0, 0, 255), Paper = new Color32(250, 249, 246, 255), White = new Color32(255, 255, 255, 255);

        public PenLines() { mesh = new Mesh(); mesh.MarkDynamic(); }
        public void Clear() { v.Clear(); uv.Clear(); col.Clear(); tri.Clear(); }

        /// stroke from a to b, w thick
        public void Line(Vector2 a, Vector2 b, float w, Color32 c)
        {
            float r = w / 2, e = r + 1.5f; Vector2 d = b - a; float len = d.magnitude; d = len > 0.001f ? d / len : Vector2.right;
            Vector2 n = new Vector2(-d.y, d.x), m = (a + b) / 2; float h = len / 2;
            Quad(m, d * (h + e), n * e, h + e, e, h, r, c);
        }
        /// filled ellipse
        public void Dot(Vector2 p, float rx, float ry, Color32 c) { float k = (ry + 1.5f) / ry; Quad(p, new Vector2(rx * k, 0), new Vector2(0, ry * k), ry * k, ry * k, 0, ry, c); }

        void Quad(Vector2 m, Vector2 x, Vector2 y, float ux, float uy, float h, float r, Color32 c)
        {
            int i = v.Count;
            v.Add((m - x - y) * K); v.Add((m + x - y) * K); v.Add((m + x + y) * K); v.Add((m - x + y) * K);
            uv.Add(new Vector4(-ux, -uy, h, r)); uv.Add(new Vector4(ux, -uy, h, r)); uv.Add(new Vector4(ux, uy, h, r)); uv.Add(new Vector4(-ux, uy, h, r));
            for (int k = 0; k < 4; k++) col.Add(c);
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
        }

        public void Apply()
        {
            mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(col); mesh.SetTriangles(tri, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000);      // never hidden because it is far from the middle: the level is 372 units tall
        }
    }
}
