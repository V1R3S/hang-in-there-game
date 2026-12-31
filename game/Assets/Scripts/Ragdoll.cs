using UnityEngine;

namespace Slap
{
    /// What is left of him after a death. Each cause has its own silly act. It goes on while the next try already runs.
    public class Ragdoll : MonoBehaviour
    {
        StickmanRig rig, legs; SpriteRenderer ash; readonly Vector2[] cutJ = new Vector2[StickmanRig.Count]; Vector2 legPos, legVel; float legTurn;
        readonly Vector2[] p = new Vector2[StickmanRig.Count], q = new Vector2[StickmanRig.Count];   // now and one step before, in screen pixels
        static readonly int[,] Links = { { 0, 1 }, { 1, 2 }, { 0, 2 }, { 1, 3 }, { 3, 4 }, { 1, 5 }, { 5, 6 }, { 2, 7 }, { 7, 8 }, { 2, 9 }, { 9, 10 } };
        readonly float[] len = new float[11];
        Cause cause; float t, turn, turnV, mirror, rest; Vector2 pos, vel; bool floppy; int step;
        const float S4 = 4 / StickmanRig.Size;                     // joints are in the pixels of the big poses
        const float G = 900 * S4;
        public bool Busy => t < 2.4f && rig != null && (rig.Visible || ash.enabled);

        public static Ragdoll Make(Transform parent)
        {
            var o = new GameObject("Ragdoll"); o.transform.SetParent(parent, false); var r = o.AddComponent<Ragdoll>();
            r.rig = StickmanRig.Make("rig", o.transform, 11); r.rig.Visible = false; r.legs = StickmanRig.Make("legs", o.transform, 11); r.legs.Visible = false; r.legs.part = 2; r.ash = Art.Make("ash", o.transform, 11); LineBoil.Add(r.ash, "ash"); r.ash.enabled = false; r.t = 99;
            return r;
        }

        static float R(float a, float b) => Random.Range(a, b);

        /// at = feet in game units
        public void Begin(Cause why, StickmanRig from, Vector2 at, Vector2 v, int facing, float floorY)
        {
            cause = why; t = 0; pos = at; vel = v; mirror = facing; turn = 0; floppy = false; step = 0; rest = floorY; ash.enabled = false; ash.transform.localScale = Vector3.one;
            for (int i = 0; i < rig.J.Length; i++) rig.J[i] = from.J[i];
            rig.Visible = true; rig.part = 0; legs.Visible = false; rig.transform.localPosition = Vector3.zero; rig.silhouette = false; rig.hatch = 0; rig.openHands = 0; rig.alpha = 1; rig.zoom = 1; rig.mood = Mood.Dead; rig.look = Vector2.zero; rig.Order = 11;
            float side = Random.value < .5f ? -1 : 1; transform.localPosition = U.Pos(at.x, at.y);
            switch (why)
            {
                case Cause.Spike: vel = new Vector2(side * R(45, 95), R(225, 285)); turnV = -side * R(8, 14); break;
                case Cause.Bomb: rig.silhouette = true; vel = new Vector2(side * R(35, 110), R(270, 350)); turnV = -side * R(3, 8); break;
                case Cause.Fall:                                        // the dead line cuts him in two: the upper half jumps up, the legs fall on
                    for (int i = 0; i < cutJ.Length; i++) { cutJ[i] = from.J[i]; legs.J[i] = from.J[i]; }
                    rig.part = 1; rig.mood = Mood.Dead; legs.Visible = true; legs.alpha = 1; legs.zoom = 1; legs.mood = Mood.Dead; legs.Order = 11;
                    pos = at; vel = new Vector2(side * R(26, 48), R(150, 190)); turnV = -side * R(3, 6); legPos = at; legVel = new Vector2(-side * R(14, 30), Mathf.Min(v.y, -40) * .6f); legTurn = 0; break;
                case Cause.Fire: rig.mood = Mood.Scared; rig.hatch = .6f; vel = new Vector2(facing * 26, 8); break;
                case Cause.Clock: rig.mood = Mood.Dead; vel = new Vector2(side * R(150, 230), R(250, 330)); pos = at + new Vector2(0, 3); turnV = -side * R(500, 800); break;      // time is up: he is blown away in one piece
            }
        }
        public void Hide() { rig.Visible = false; legs.Visible = false; ash.enabled = false; t = 99; }

        void Update()
        {
            float dt = Clock.Dt * Game.I.speed;
            if (!rig.Visible && !ash.enabled || dt <= 0) return;
            float before = t; t += dt;
            if (t > 2.4f) { Hide(); return; }
            if (t < .05f) return;                                      // tiny freeze first
            switch (cause)
            {
                case Cause.Spike:                                       // stiff like a plank
                    Fly(dt); rig.Pose(Plank(), 1, mirror, turn); break;
                case Cause.Bomb:
                    if (t < .4f) { Fly(dt); StickPose b = StickPose.Fall(t * 3); rig.Pose(b, .5f, mirror, turn); }
                    else { if (!floppy) Flop(R(-500, 500)); Drop(dt); }
                    if (step++ % 5 == 0 && t < 1) Effects.I.Emit("puff" + Random.Range(0, 4), pos + new Vector2(0, 8), Vector2.zero, .4f, .5f, .2f, -30, 40, null, false, 7);
                    break;
                case Cause.Fire:
                    if (t < .5f) { pos += vel * dt; vel.x = Mathf.Cos(t * 30) * 60; rig.Pose(StickPose.Panic(t), .6f, mirror); rig.hatch = Mathf.Lerp(.5f, 1, t * 2); if (step++ % 3 == 0) Effects.I.Emit("flame" + step % 4, pos + new Vector2(R(-3, 3), 10), new Vector2(0, 30), .2f, .6f, .25f, 0, 0, InkSplash.Fire, false, 12); }
                    else
                    {
                        if (rig.Visible) { rig.Visible = false; ash.enabled = true; vel = Vector2.zero; Effects.I.Emit("puff1", pos + new Vector2(0, 12), new Vector2(0, 12), .6f, .7f, 1.3f); ash.color = Color.white; }
                        vel.y -= 700 * dt; pos.y += vel.y * dt; if (pos.y < rest) { if (vel.y < -60) Effects.I.Dust(new Vector2(pos.x, rest), Vector2.up, 3, 14); pos.y = rest; vel.y = 0; }
                        if ((int)(before * 5) != (int)(t * 5)) Effects.I.Emit("puff" + Random.Range(0, 4), pos + new Vector2(0, 9), new Vector2(R(-3, 3), 18), .7f, .25f, .6f);      // the hat of smoke
                        ash.color = new Color(1, 1, 1, Mathf.Clamp01((2.3f - t) * 3));
                    }
                    break;
                case Cause.Fall:
                    {
                        Fly(dt); legVel.y -= 900 * dt; legPos += legVel * dt; legTurn -= turnV * 1.4f * dt; float fade = Mathf.Clamp01((1.5f - t) * 2.5f); rig.alpha = legs.alpha = fade;
                        Vector2 mid = (cutJ[StickmanRig.Neck] + cutJ[StickmanRig.Hip]) / 2;
                        void Turn(StickmanRig r, float a) { float c = Mathf.Cos(a), s = Mathf.Sin(a); for (int i = 0; i < cutJ.Length; i++) { Vector2 d = cutJ[i] - mid; r.J[i] = new Vector2(d.x * c - d.y * s, d.x * s + d.y * c) + mid; } }
                        Turn(rig, turn); Turn(legs, legTurn);
                        legs.transform.localPosition = new Vector3((legPos.x - pos.x) * U.K, (legPos.y - pos.y) * U.K);
                        if (t > 1.5f) { Hide(); return; }
                        break;
                    }
                case Cause.Clock:                                       // thrown away like a doll, all in one piece
                    if (!floppy) Flop(turnV);
                    Drop(dt); break;
            }
            transform.localPosition = floppy ? Vector3.zero : (Vector3)U.Pos(pos.x, pos.y);
            if (ash.enabled) ash.transform.localPosition = Vector3.zero;
        }

        static StickPose Plank() { StickPose p = StickPose.Idle(0); p.h1 = new Vector2(-9, 42); p.h2 = new Vector2(9, 42); p.f1 = new Vector2(-3, -2); p.f2 = new Vector2(4, -2); p.head = Vector2.up; p.look = Vector2.zero; return p; }
        void Fly(float dt) { vel.y -= 900 * dt; pos += vel * dt; turn += turnV * dt; }
        void Tip(float a) { StickPose p = StickPose.Shrug(0); rig.Pose(p, 1, mirror); float c = Mathf.Cos(a), s = Mathf.Sin(a); for (int i = 0; i < rig.J.Length; i++) { Vector2 v = rig.J[i]; rig.J[i] = new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); } }

        // ---- the floppy part: points that hang together, thrown around by gravity
        void Flop(float spin)
        {
            floppy = true; Vector2 o = new Vector2((pos.x - U.Mid) * S4, pos.y * S4), v = vel * S4; float h = World.Dt;
            for (int i = 0; i < p.Length; i++) { p[i] = o + rig.J[i]; Vector2 r = rig.J[i] - rig.J[2]; Vector2 pv = v + new Vector2(-r.y, r.x) * spin * .012f + Random.insideUnitCircle * 160; q[i] = p[i] - pv * h; }
            for (int i = 0; i < 11; i++) len[i] = i < 2 || i > 2 ? Vector2.Distance(p[Links[i, 0]], p[Links[i, 1]]) : 60;
            left = 0;
        }
        float left;
        void Drop(float dt)
        {
            left += dt; Level L = Game.I.world.level;
            while (left > World.Dt)
            {
                left -= World.Dt; float h = World.Dt;
                for (int i = 0; i < p.Length; i++) { Vector2 n = p[i] + (p[i] - q[i]) * .996f + new Vector2(0, -G * h * h); q[i] = p[i]; p[i] = n; }
                for (int k = 0; k < 5; k++) for (int i = 0; i < 11; i++) { int a = Links[i, 0], b = Links[i, 1]; Vector2 d = p[b] - p[a]; float m = Mathf.Max(.01f, d.magnitude); d *= (m - len[i]) / m * .5f; p[a] += d; p[b] -= d; }
                for (int i = 0; i < p.Length; i++)
                    foreach (Box b in L.boxes)
                    {
                        float x = p[i].x / S4 + U.Mid, y = p[i].y / S4, r = i == 0 ? 2.4f : .8f; if (x < b.x0 - r || x > b.x1 + r || y > b.y1 + r || y < b.y0 - r) continue;
                        float top = b.y1 + r - y, le = x - b.x0 + r, ri = b.x1 + r - x;
                        if (top < le && top < ri) { p[i].y += top * S4; q[i].x = Mathf.Lerp(q[i].x, p[i].x, .3f); } else if (le < ri) p[i].x -= le * S4; else p[i].x += ri * S4;
                    }
            }
            for (int i = 0; i < p.Length; i++) rig.J[i] = p[i];
            pos = new Vector2(p[2].x / S4 + U.Mid, p[2].y / S4 - 8);
        }
    }
}
