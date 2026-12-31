using UnityEngine;

namespace Slap
{
    /// Small flying drawings: dust, sparks, bits, drops. Everything comes from a pool, nothing is created during play.
    public class Effects : MonoBehaviour
    {
        class Bit { public SpriteRenderer r; public Vector2 p, v; public float life, t, s0, s1, g, rot, rotV, drag, a; public bool on; }
        readonly Bit[] pool = new Bit[170]; int next;
        public static Effects I;
        float shakePx, shakeTime, shakeFull;
        public Vector2 Shake { get; private set; }

        void Awake()
        {
            I = this;
            for (int i = 0; i < pool.Length; i++) { pool[i] = new Bit { r = Art.Make("dust0", transform, 8) }; pool[i].r.enabled = false; }
        }

        /// p, v in game units. s0, s1 = size at start and end. ink = use c as pen color, else c is the paint color.
        public void Emit(string name, Vector2 p, Vector2 v, float life, float s0 = 1, float s1 = 1, float g = 0, float rotV = 0, Color? c = null, bool ink = false, int order = 8, float drag = 0, float rot = 0, float a = 1)
        {
            Bit b = pool[next]; next = (next + 1) % pool.Length;
            Sprite[] f = Art.Frames(name); if (f.Length == 0) return;
            b.r.sprite = f[Random.Range(0, f.Length)]; b.r.sortingOrder = order; b.r.sharedMaterial = ink ? Art.Ink : Art.Paint;
            Color q = c ?? Color.white; b.r.color = q; b.p = p; b.v = v; b.life = life; b.t = 0; b.s0 = s0; b.s1 = s1; b.g = g; b.rotV = rotV; b.rot = rot; b.drag = drag; b.a = a; b.on = true; b.r.enabled = true;
            Place(b);
        }
        static void Place(Bit b)
        {
            float k = b.t / b.life; Transform t = b.r.transform; t.localPosition = U.Pos(b.p.x, b.p.y); t.localScale = Vector3.one * Mathf.Lerp(b.s0, b.s1, 1 - (1 - k) * (1 - k)); t.localRotation = Quaternion.Euler(0, 0, b.rot);
            Color c = b.r.color; c.a = b.a * Mathf.Clamp01((1 - k) * 2.6f); b.r.color = c;
        }

        public void ShakeIt(float px, float time) { px = Mathf.Clamp(px, 4, 16); time = Mathf.Min(time, .25f); if (px < shakePx * (shakeTime / Mathf.Max(.01f, shakeFull))) return; shakePx = px; shakeTime = shakeFull = time; }

        public void Clear() { foreach (Bit b in pool) { b.on = false; b.r.enabled = false; } shakeTime = 0; Shake = Vector2.zero; }

        void Update()
        {
            float dt = Clock.Dt * Game.I.speed;
            if (dt > 0) foreach (Bit b in pool)
            {
                if (!b.on) continue;
                b.t += dt; if (b.t >= b.life) { b.on = false; b.r.enabled = false; continue; }
                b.v.y -= b.g * dt; if (b.drag > 0) b.v *= Mathf.Exp(-b.drag * dt); b.p += b.v * dt; b.rot += b.rotV * dt; Place(b);
            }
            shakeTime -= Clock.Dt;
            Shake = shakeTime > 0 ? Random.insideUnitCircle.normalized * shakePx * (shakeTime / shakeFull) : Vector2.zero;
        }

        // ---- ready-made groups
        static float R(float a, float b) => Random.Range(a, b);
        public void Dust(Vector2 p, Vector2 dir, int n, float force = 30, float size = 1)
        {
            for (int i = 0; i < n; i++) Emit("dust" + Random.Range(0, 4), p + new Vector2(R(-2, 2), R(-1, 1.5f)), dir * R(.4f, 1.1f) * force + new Vector2(R(-8, 8), R(0, 14)), R(.22f, .42f), .5f * size, 1.25f * size, 0, R(-120, 120), null, false, 8, 5);
        }
        public void Crumbs(Vector2 p, int n, float w) { for (int i = 0; i < n; i++) Emit("crumb" + Random.Range(0, 4), p + new Vector2(R(-w, w), 0), new Vector2(R(-10, 10), R(-5, 14)), R(.4f, .7f), R(.8f, 1.4f), .7f, 420, R(-400, 400)); }
        public void Bits(Vector2 p, int n, float force, string kind = "bit", int kinds = 6) { for (int i = 0; i < n; i++) { float a = R(0, 6.28f); Emit(kind + Random.Range(0, kinds), p, new Vector2(Mathf.Cos(a), Mathf.Sin(a) + .35f) * R(.4f, 1) * force, R(.5f, .9f), R(.8f, 1.3f), .8f, 420, R(-500, 500), null, false, 9); } }
        public void Sparks(Vector2 p, Color? c = null) { for (int i = 0; i < 4; i++) { float a = i * 1.57f + .78f; Emit("speed" + i % 3, p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 5, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 46, .16f, .3f, .12f, 0, 0, c ?? InkSplash.I.InkNow, true, 14, 0, a * Mathf.Rad2Deg); } }
        public void Drops(Vector2 p, int n, float force, Color c) { for (int i = 0; i < n; i++) { float a = R(0, 6.28f); Emit("drop" + Random.Range(0, 4), p, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R(.3f, 1) * force, R(.35f, .7f), R(.5f, 1.3f), .3f, 160, 0, c, false, 7, 2); } }
    }
}
