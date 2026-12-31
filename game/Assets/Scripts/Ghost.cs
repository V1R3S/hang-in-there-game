using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Slap
{
    /// The pale pencil man: your own best climb, climbing again beside you. It is only a drawing, it touches nothing.
    /// Where he was is written down 12 times per second of play. The climb that got highest is kept, also after the page is closed.
    public class Ghost : MonoBehaviour
    {
        const float Rate = 12f, Strength = .5f; const int Most = 1800; const string Key = "slapjam4g";
        readonly List<Vector2> now = new List<Vector2>(); Vector2[] best = new Vector2[0]; float bestHigh, shown; StickmanRig rig; World w; Game g;
        public bool Has => best.Length > 1;

        public void Build(World world)
        {
            g = Game.I; w = world; rig = StickmanRig.Make("pencil man", transform, 7); rig.ghost = Strength; rig.Visible = false;
            try { Read(Web.Load(Key) ?? ""); } catch { best = new Vector2[0]; bestHigh = 0; }
        }

        /// the run is over (or left): keep it if it got higher than the one we have. At the very top the quicker one wins
        public void Keep()
        {
            if (!w.practice && now.Count > 5)
            {
                float top = w.level.TotalHeight - .5f; bool higher = w.highest > bestHigh + 1, quicker = w.highest >= top && bestHigh >= top && now.Count < best.Length;
                if (higher || quicker) { best = now.ToArray(); bestHigh = w.highest; try { Web.Save(Key, Write()); } catch { } }
            }
            now.Clear();
        }

        /// for the capture tool: start without a pencil man
        public void Forget() { best = new Vector2[0]; bestHigh = 0; now.Clear(); try { Web.Save(Key, ""); } catch { } }

        void LateUpdate()
        {
            if (w == null) return;
            bool run = g.screen != Game.Screen.Menu && !w.practice && !g.Touring;
            if (run && w.phase == Phase.Playing) while (now.Count < Most && now.Count <= w.runTime * Rate) now.Add(new Vector2(w.x, w.y));
            if (w.runTime * Rate < now.Count - 2) now.Clear();      // a new run began without Keep

            float t = w.runTime * Rate; int i = (int)t; bool on = run && Has && i < best.Length - 1 && (w.phase == Phase.Playing || w.phase == Phase.Ready || w.phase == Phase.Dying);
            shown = Mathf.MoveTowards(shown, on ? 1 : 0, Clock.Dt * 4); rig.Visible = shown > .02f; if (!rig.Visible || !on) return;
            Vector2 a = best[i], b = best[i + 1], v = (b - a) * Rate; bool jump = v.sqrMagnitude > 700 * 700;      // he died there and came back somewhere else
            Vector2 p = jump ? a : Vector2.Lerp(a, b, t - i); if (jump) v = Vector2.zero;
            float near = Vector2.Distance(p, new Vector2(w.x, w.y));
            rig.ghost = Mathf.Max(.016f, Strength * shown * Mathf.Clamp01((near - 5) / 14f));      // he fades when he is on top of you
            StickPose q = v.magnitude < 12 ? StickPose.Idle(Clock.Now) : v.y > 0 ? StickPose.Rise(Clock.Now) : StickPose.Fall(Clock.Now);
            rig.Pose(q, 1 - Mathf.Exp(-14 * Clock.Dt), v.x < -4 ? -1 : 1); rig.transform.localPosition = U.Pos(p.x, p.y);
        }

        // ---- saving: the height, then x and y of every place in half u, in base 36
        const string D = "0123456789abcdefghijklmnopqrstuvwxyz";
        static void Put(StringBuilder s, int n) { n = Mathf.Clamp(n, 0, 36 * 36 * 36 - 1); s.Append(D[n / 1296]).Append(D[n / 36 % 36]).Append(D[n % 36]); }
        static int Get(string s, int at) => D.IndexOf(s[at]) * 1296 + D.IndexOf(s[at + 1]) * 36 + D.IndexOf(s[at + 2]);
        string Write()
        {
            var s = new StringBuilder(best.Length * 6 + 16); s.Append(bestHigh.ToString("0.0", CultureInfo.InvariantCulture)).Append('|');
            foreach (Vector2 p in best) { Put(s, Mathf.RoundToInt(p.x * 2)); Put(s, Mathf.RoundToInt((p.y + 400) * 2)); }
            return s.ToString();
        }
        void Read(string s)
        {
            int bar = s.IndexOf('|'); if (bar < 1) return;
            bestHigh = float.Parse(s.Substring(0, bar), CultureInfo.InvariantCulture); int n = (s.Length - bar - 1) / 6; var l = new Vector2[n];
            for (int i = 0; i < n; i++) { int at = bar + 1 + i * 6; l[i] = new Vector2(Get(s, at) / 2f, Get(s, at + 3) / 2f - 400); }
            best = l;
        }
    }
}
