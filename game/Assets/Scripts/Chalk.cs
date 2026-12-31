using System.Collections.Generic;
using UnityEngine;

namespace Slap
{
    /// Notes written on the page by hand with a pencil: the height numbers on the left wall, the mark of the best climb,
    /// one short warning at the first ledge of each danger, and the words DEAD LINE at the red line.
    /// They are written again a few times per second with a slightly different hand, so they are never quite still.
    public class Chalk : MonoBehaviour
    {
        class Note { public string[] lines; public Vector2 at, to; public int icon, zone; public bool arrow; }      // at = middle of the text in u, to = where the arrow points
        public const float Metre = 10f;                          // 10 u are one metre on the wall
        const float PerSecond = 3f, Small = 13f, Hand = 15f;     // how often the hand changes, the size of the wall numbers and of the notes in pixels
        static readonly Color32 Pencil = new Color32(150, 0, 0, 255), Faint = new Color32(105, 0, 0, 255), Red = new Color32(229, 56, 59, 255);
        PenLines pen; World w; Game g; readonly List<Note> notes = new List<Note>(); int frame; float alpha = 1;
        // Every ten seconds of a run a pencil comes and writes a few words beside him. It does nothing to him: it only talks
        static readonly string[] Says = { "TEN SECONDS OLDER.", "STILL CLIMBING?", "DON'T LOOK DOWN.", "TICK. TICK.", "I DREW THAT WALL.", "NICE HANDS.", "HANG IN THERE.", "KEEP GOING.", "THAT WAS CLOSE.", "TEN MORE. GO." };
        string said = ""; Vector2 saidAt; float saidT = 99; int saidTen, saidN;
        const float SayWrite = .9f, SayStay = 3.2f;

        public void Build(World world)
        {
            g = Game.I; w = world; pen = new PenLines();
            gameObject.AddComponent<MeshFilter>().sharedMesh = pen.mesh; var r = gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = Art.Line; r.sortingOrder = 2;
            Level L = w.level; int spike = -1, bomb = -1;
            for (int i = 0; i < L.boxes.Length; i++)
            {
                Box b = L.boxes[i]; if (b.practice || b.y1 <= 60) continue;
                if (b.kind == Kind.Block && b.section == 1 && b.H <= Level.Slab + .1f && (spike < 0 || b.y1 < L.boxes[spike].y1)) spike = i;
                if (b.kind == Kind.Bomb && (bomb < 0 || b.y1 < L.boxes[bomb].y1)) bomb = i;
            }
            if (spike >= 0) Add(L.boxes[spike], 1, 1, "DON'T STAND", "STILL");
            if (bomb >= 0) Add(L.boxes[bomb], 2, 2, "IT BLOWS UP.", "LEAVE LATE =", "BIG JUMP");
            // fire has no block of its own: its note stands at the left wall, out of the way of the big clock and of the first ledges
            for (int s = 1; s <= L.stages; s++) if (L.zone[s] == 3)
            {
                string[] fire = { "FIRE FALLS.", "WATCH THE TOP" }; float wide = Wide(fire); Vector2 p = new Vector2(Level.Inner0 + wide / 2 + 9, L.lineY[s] + 96);
                foreach (float up in new[] { 96f, 84f, 108f, 72f, 120f, 60f }) if (Free(new Vector2(p.x, L.lineY[s] + up), wide, 44, out p)) break;
                notes.Add(new Note { lines = fire, at = p, icon = 3, zone = 3 }); break;
            }
            // the ending: what is written above the last line, for the few who get there
            notes.Add(new Note { lines = new[] { "THE TOP.", "NOTHING UP HERE.", "NICE VIEW, THOUGH." }, at = new Vector2(U.Mid, L.GoalY + 140), icon = 0, zone = 3 });
        }

        void Add(Box b, int icon, int zone, params string[] lines)
        {
            // a note stands beside a wall, on the side of its block: the middle of the page belongs to the big clock
            float wide = Wide(lines), high = lines.Length * 7 + 22, left = Level.Inner0 + wide / 2 + 9, right = Level.Inner1 - wide / 2 - 7; bool found = false;
            Vector2 p = new Vector2(b.CX < U.Mid ? left : right, b.y1 + 34);
            foreach (float x in new[] { p.x, p.x == left ? right : left, Mathf.Clamp(b.CX, left, right) })
            {
                foreach (float up in new[] { 32f, 42f, 24f, 52f, 62f, -28f, -40f }) if (Free(new Vector2(x, b.y1 + up), wide, high, out Vector2 q)) { p = q; found = true; break; }
                if (found) break;
            }
            notes.Add(new Note { lines = lines, at = p, to = new Vector2(Mathf.Clamp(p.x, b.x0 + 6, b.x1 - 6), p.y > b.y1 ? b.y1 + 4 : b.y0 - 4), icon = icon, zone = zone, arrow = true });
        }

        static float Wide(string[] lines) { float wide = 0; foreach (string s in lines) wide = Mathf.Max(wide, Width(s, Hand) / 4); return wide; }
        /// is there no block, no line and no other note where the note would be written?
        bool Free(Vector2 mid, float wide, float high, out Vector2 at)
        {
            at = mid;
            for (int s = 2; s <= w.level.stages + 1; s++) if (Mathf.Abs(w.level.lineY[s] - mid.y) < high / 2 + 6) return false;
            foreach (Note n in notes) if (Mathf.Abs(n.at.x - mid.x) < wide && Mathf.Abs(n.at.y - mid.y) < high + 10) return false;
            foreach (Box b in w.level.boxes) if (b.kind != Kind.Wall && !b.practice && mid.x + wide / 2 + 3 > b.x0 && mid.x - wide / 2 - 3 < b.x1 && mid.y + high / 2 + 3 > b.y0 && mid.y - high / 2 - 3 < b.y1) return false;
            return true;
        }

        // ---- the hand
        static float H(int a, int b) { unchecked { uint x = (uint)(a * 374761393 + b * 668265263); x = (x ^ (x >> 13)) * 1274126177; return ((x ^ (x >> 16)) & 0xffff) / 32767.5f - 1f; } }
        public static float Width(string s, float size) { float x = 0, k = size / 6; foreach (char c in s) x += (c == ' ' ? 2.4f : ChalkFont.G.TryGetValue(c, out float[][] gl) ? gl[0][0] + 1.5f : 0) * k; return x - 1.5f * k; }

        /// one line of handwriting. p = its middle on the base line, in pixels of the page
        void Write(string s, Vector2 p, float size, Color32 c, int seed, float thick, bool halo = false)
        {
            float k = size / 6, x = p.x - Width(s, size) / 2; int n = 0;
            foreach (char ch in s)
            {
                n++; if (ch == ' ') { x += 2.4f * k; continue; }
                if (!ChalkFont.G.TryGetValue(ch, out float[][] gl)) continue;
                float lift = H(seed + n, frame * 7 + 1) * .5f * k, lean = .13f + H(seed + n, 3) * .05f;
                for (int pass = halo ? 0 : 1; pass < 2; pass++)
                    for (int st = 1; st < gl.Length; st++)
                    {
                        float[] q = gl[st]; Vector2 last = Vector2.zero;
                        for (int i = 0; i + 1 < q.Length; i += 2)
                        {
                            int id = seed * 31 + n * 131 + st * 17 + i;
                            Vector2 v = new Vector2(x + (q[i] + (6 - q[i + 1]) * lean + H(id, frame) * .22f) * k, p.y + (6 - q[i + 1] + H(id, frame + 9) * .22f) * k + lift);
                            if (i > 0) pen.Line(last, v, pass == 0 ? thick + 5 : thick, pass == 0 ? A(PenLines.Paper, c.a / 255f) : c);
                            last = v;
                        }
                    }
                x += (gl[0][0] + 1.5f) * k;
            }
        }
        void Stroke(Vector2 a, Vector2 b, float thick, Color32 c, int id) { Vector2 j = new Vector2(H(id, frame), H(id, frame + 5)) * 1.1f, j2 = new Vector2(H(id + 1, frame), H(id + 1, frame + 5)) * 1.1f; pen.Line(a + j, b + j2, thick, c); }
        static Vector2 Px(float x, float y) => (Vector2)(U.Pos(x, y) * 32);
        static Color32 A(Color32 c, float a) { c.a = (byte)(c.a * Mathf.Clamp01(a)); return c; }

        void LateUpdate()
        {
            if (w == null) return;
            frame = (int)(Clock.Now * PerSecond) % 2; pen.Clear();
            float low = g.ViewY - 30, high = g.ViewY + World.ScreenH + 30;
            alpha = Mathf.MoveTowards(alpha, g.screen == Game.Screen.Pause ? .35f : 1, Clock.Dt * 4);

            // the wall is a ruler: a short mark every 5 metres, a number every 10
            for (int m = Mathf.Max(1, Mathf.CeilToInt(low / (Metre * 5))); m * Metre * 5 < Mathf.Min(high, w.level.TotalHeight + 1); m++)
            {
                float y = m * Metre * 5; bool ten = m % 2 == 0; Vector2 p = Px(Level.Inner0, y);
                Stroke(p + new Vector2(ten ? -13 : -8, 0), p + new Vector2(ten ? 13 : 7, 0), ten ? 1.9f : 1.5f, A(Pencil, alpha), m * 3);
                if (ten) Write((m * 5).ToString(), Px(Level.Inner0, y) + new Vector2(-17, 6), Small, A(Pencil, alpha), m, 1.5f, true);
            }
            // the best climb so far: a small red mark on the same wall
            float best = Mathf.Max(SaveData.bestPart * w.level.TotalHeight, w.practice ? 0 : w.highest);
            if (best > 12 && best > low && best < high) { Vector2 p = Px(Level.Inner0, best); Color32 c = A(Red, alpha); Stroke(p + new Vector2(-14, 0), p + new Vector2(16, 0), 2.2f, c, 901); Stroke(p + new Vector2(16, 0), p + new Vector2(27, 6), 2, c, 903); Stroke(p + new Vector2(16, 0), p + new Vector2(27, -6), 2, c, 905); Stroke(p + new Vector2(27, 6), p + new Vector2(27, -6), 2, c, 907); }

            // the warnings, where the danger is met for the first time
            float show = g.level.reveal * alpha;
            if (show > .02f) for (int i = 0; i < notes.Count; i++)
            {
                Note n = notes[i]; if (n.at.y < low - 40 || n.at.y > high + 40) continue;
                Color32 c = A(Pencil, show); Vector2 mid = Px(n.at.x, n.at.y); float lh = Hand * 1.75f, top = mid.y + (n.lines.Length - 1) * lh / 2;
                for (int l = 0; l < n.lines.Length; l++) Write(n.lines[l], new Vector2(mid.x, top - l * lh - Hand / 2), Hand, c, 50 + i * 20 + l, 1.7f, true);
                Vector2 ic = new Vector2(mid.x, top + Hand + 14); bool below = n.arrow && n.to.y < n.at.y;
                if (n.arrow)
                {
                    Vector2 a = new Vector2(mid.x, below ? top - n.lines.Length * lh + 4 : top + Hand + 4), b = Px(n.to.x, n.to.y), d = (b - a).normalized, s = new Vector2(-d.y, d.x);
                    Stroke(a, b, 1.6f, c, 300 + i); Stroke(b, b - d * 9 + s * 5, 1.6f, c, 310 + i); Stroke(b, b - d * 9 - s * 5, 1.6f, c, 320 + i);
                    if (!below) ic = new Vector2(mid.x, top - n.lines.Length * lh - 12);
                }
                Icon(n.icon, ic, show, 400 + i * 10);
            }
            // the pencil that talks
            {
                bool run = g.screen == Game.Screen.Play && !w.practice && !g.Touring; int ten = Mathf.FloorToInt(w.runTime / 10f);
                if (!run || w.runTime < 1) { saidTen = ten; if (!run) saidT = 99; }
                else if (ten != saidTen && w.phase == Phase.Playing)
                {
                    saidTen = ten; said = Says[saidN++ % Says.Length]; saidT = 0; float wide = Width(said, Hand) / 4, left = Level.Inner0 + wide / 2 + 10, right = Level.Inner1 - wide / 2 - 8, x = w.x < U.Mid ? right : left; saidAt = new Vector2(x, w.y + 70);
                    foreach (float up in new[] { 70f, 86f, 54f, 100f, 40f }) if (Free(new Vector2(x, w.y + up), wide, 16, out Vector2 q)) { saidAt = q; break; }
                }
                saidT += Clock.Dt * g.speed;
                if (saidT < SayWrite + SayStay && said.Length > 0)
                {
                    float k = Mathf.Clamp01(saidT / SayWrite), fade = Mathf.Clamp01((SayWrite + SayStay - saidT) / .5f) * alpha; int n = Mathf.CeilToInt(said.Length * k); Color32 c = A(Pencil, fade);
                    Vector2 mid = Px(saidAt.x, saidAt.y); float full = Width(said, Hand), part = n > 0 ? Width(said.Substring(0, n), Hand) : 0; string now = said.Substring(0, n);
                    if (n > 0) Write(now, new Vector2(mid.x - full / 2 + part / 2, mid.y), Hand, c, 600, 1.7f, true);
                    if (k < 1 || saidT < SayWrite + .35f)
                    {
                        // the pencil itself: a long thin body, a tip, and it shakes a little while it writes
                        float lift = k < 1 ? Mathf.Abs(Mathf.Sin(saidT * 38)) * 3 : (saidT - SayWrite) * 90; Vector2 tip = new Vector2(mid.x - full / 2 + part + 4, mid.y + 2 + lift), d = new Vector2(.5f, .866f), sd = new Vector2(-d.y, d.x);
                        Color32 pc = A(Pencil, fade * Mathf.Clamp01((SayWrite + .35f - saidT) / .2f));
                        Stroke(tip, tip + d * 10 + sd * 4, 1.6f, pc, 640); Stroke(tip, tip + d * 10 - sd * 4, 1.6f, pc, 641); Stroke(tip + d * 10 + sd * 4, tip + d * 10 - sd * 4, 1.4f, pc, 642);
                        Stroke(tip + d * 10 + sd * 4, tip + d * 54 + sd * 4, 1.6f, pc, 643); Stroke(tip + d * 10 - sd * 4, tip + d * 54 - sd * 4, 1.6f, pc, 644); Stroke(tip + d * 54 + sd * 4, tip + d * 54 - sd * 4, 1.6f, pc, 645); Stroke(tip + d * 47 + sd * 4, tip + d * 47 - sd * 4, 1.4f, pc, 646);
                    }
                }
            }
            // the main menu: the best climb is a pencil note in the corner, like a note to oneself
            if (g.screen == Game.Screen.Menu && SaveData.bestPart > 0)
            {
                string b = SaveData.bestTime > 0 ? "BEST " + SaveData.bestTime.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " S" : "BEST " + Mathf.FloorToInt(SaveData.bestPart * w.level.TotalHeight / Metre + .001f) + " M";
                Write(b, Px(Level.Inner1, World.StartCam + World.ScreenH) + new Vector2(-18 - Width(b, 13) / 2, -52), 13, A(Pencil, g.hud.menuFade * .9f), 760, 1.5f, true);
            }
            // DEAD LINE: the red line has a name
            float da = g.level.DeadAlpha;
            if (da > .02f) Write("DEAD LINE", Px(Level.Inner0, w.DeathLine) + new Vector2(64, 9), 12, A(Red, da), 700, 1.6f, true);
            pen.Apply();
        }

        /// small drawings beside a note. They change with the hand: spikes go in and out, the bomb sparks, the flame flickers
        void Icon(int kind, Vector2 p, float a, int id, float z = 1)
        {
            Color32 c = A(Pencil, a), r = A(Red, a); float f = frame, t = z < 1 ? 1.3f : 1.7f; Vector2 V(float x, float y) => p + new Vector2(x, y) * z;
            if (kind == 1) { float h = 9 + f * 6; for (int i = -2; i < 2; i++) { Stroke(V(i * 9, -4), V(i * 9 + 4.5f, h - 4), t, r, id + i); Stroke(V(i * 9 + 4.5f, h - 4), V(i * 9 + 9, -4), t, r, id + i + 9); } Stroke(V(-22, -4), V(22, -4), t, c, id + 30); }
            else if (kind == 2) { for (int i = 0; i < 8; i++) { float an = i * Mathf.PI / 4 + f * .39f, r0 = 4 + f * 2, r1 = (i % 2 == 0 ? 13 : 9) + f * 3; Vector2 d = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); Stroke(p + d * r0 * z, p + d * r1 * z, t, r, id + i); } }
            else if (kind == 3) { float s = f == 0 ? 1 : -1; Color32 o = A(new Color32(232, 89, 12, 255), a); Stroke(V(0, -10), V(-6, -2), t, o, id); Stroke(V(-6, -2), V(s * 2.5f, 11), t, o, id + 1); Stroke(V(s * 2.5f, 11), V(6, -2), t, o, id + 2); Stroke(V(6, -2), V(0, -10), t, o, id + 3); for (int i = -1; i <= 1; i++) Stroke(V(i * 8, 15), V(i * 8, 22 + f * 3), t - .3f, c, id + 5 + i); }      // it falls: the streaks are above it
            else if (kind == 4) { for (int i = 0; i < 10; i++) { float a0 = i * Mathf.PI / 5, a1 = (i + 1) * Mathf.PI / 5; Stroke(V(Mathf.Cos(a0) * 13, Mathf.Sin(a0) * 13 + 3), V(Mathf.Cos(a1) * 13, Mathf.Sin(a1) * 13 + 3), t, r, id + i); } Stroke(V(0, 3), V(0, 12), t, r, id + 11); Stroke(V(0, 3), V(f == 0 ? 6 : 5, f == 0 ? 0 : -2), t, r, id + 12); }      // a clock
            else if (kind == 5) { for (int i = -2; i <= 2; i++) Stroke(V(i * 9 - 3, -2), V(i * 9 + 3, -2), t, r, id + i + 2); Stroke(V(0, 16), V(0, -10 - f * 2), t, c, id + 6); Stroke(V(0, -10 - f * 2), V(-5, -3 - f * 2), t, c, id + 7); Stroke(V(0, -10 - f * 2), V(5, -3 - f * 2), t, c, id + 8); }      // down through the red line
        }
    }
}
