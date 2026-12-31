using System;
using System.Collections.Generic;

namespace Slap
{
    /// One thing the bot does: wait, aim, throw, and press once in the air (or not).
    public struct Act
    {
        public float wait;                       // seconds from being ready until the throw
        public float angle, power;               // aim
        public float pressAt;                    // seconds after the throw to press, or -1
    }

    public class Node
    {
        public World w; public Node from; public Act act; public float t, f;
    }

    /// Finds a way up with normal throws only: never a perfect catch, never a blast, never more than 85% power.
    public class Bot
    {
        public float react = 0.28f;              // a quick human: seconds between landing and the next throw
        public float maxPower = 0.85f;
        public int budget = 9000;                // how many positions it may look at
        public bool allowBlast;
        public int looked;
        public string trouble = "";

        static readonly float[] Powers = { 0.35f, 0.55f, 0.7f, 0.85f };

        public List<Act> Solve(World start, float goalY, out Node best)
        {
            var open = new SortedSet<Node>(Comparer<Node>.Create((a, b) => a.f != b.f ? a.f.CompareTo(b.f) : a.GetHashCode().CompareTo(b.GetHashCode())));
            var seen = new Dictionary<long, float>();
            var first = new Node { w = start.Clone() };
            if (first.w.phase == Phase.Ready) Wake(first.w);
            first.f = Guess(first.w, goalY); open.Add(first); best = first; looked = 0;
            while (open.Count > 0 && looked < budget)
            {
                Node n = open.Min; open.Remove(n); looked++;
                if (n.w.highest > best.w.highest) best = n;
                if (Done(n.w, goalY)) { best = n; return Path(n); }
                foreach (Node k in Next(n, goalY))
                {
                    long key = Key(k.w);
                    if (seen.TryGetValue(key, out float old) && old <= k.t + 0.02f) continue;
                    seen[key] = k.t; open.Add(k);
                }
            }
            trouble = $"stuck at {best.w.highest:0} u after looking at {looked} positions";
            return null;
        }

        /// a short tap that only starts the clock
        public static void Wake(World w) { w.Press(w.time, 90, 160); w.Release(w.time, 90, 160); w.Step(); }

        /// the same tap, for a game that makes its own steps
        public static void Wake2(World w) { w.Press(w.time, 90, 160); w.Release(w.time, 90, 160); }

        /// Over the line is not enough: he must also hold on to something there. (He once crossed a line in the air and fell back on a burning bomb.)
        static bool Done(World w, float goalY) => w.phase == Phase.Won || (w.surface >= 0 && w.y >= goalY - 0.5f && (w.hero == Hero.Standing || w.hero == Hero.Attached));
        static float Guess(World w, float goalY) => Math.Max(0, goalY - w.y - World.BodyH / 2) / 130f;
        static long Key(World w) => ((long)(w.surface + 1) << 32) | ((long)((int)w.hero & 3) << 30) | ((long)(int)(w.x / 6) << 20) | (long)(uint)((int)(w.y / 5) + 40);

        static List<Act> Path(Node n)
        {
            var l = new List<Act>();
            for (; n.from != null; n = n.from) l.Add(n.act);
            l.Reverse(); return l;
        }

        IEnumerable<Node> Next(Node n, float goalY)
        {
            World ready = n.w.Clone();
            for (float t = 0; t < react; t += World.Dt) { ready.Step(); if (ready.phase == Phase.Dying) yield break; }
            if (ready.surface < 0) yield break;
            for (float a = 20; a <= 160; a += 7)
            {
                if (ready.ClampAngle(a) != a) continue;
                foreach (float p in Powers)
                {
                    if (p > maxPower) continue;
                    var act = new Act { wait = react, angle = a, power = p, pressAt = -1 };
                    World fly = ready.Clone();
                    Throw(fly, a, p, 0);
                    fly.Step();
                    // look where he would touch first, without pressing
                    World probe = fly.Clone(); probe.quiet = false;
                    float touch = -1, t = World.Dt;
                    World landed = null;
                    while (t < 1.6f)
                    {
                        probe.events.Clear(); probe.Step(); t += World.Dt;
                        if (probe.phase != Phase.Playing && probe.phase != Phase.Won) break;
                        if (touch < 0) foreach (Event e in probe.events) if (e.type == Ev.Bounce) touch = t;
                        if (Done(probe, goalY) || probe.hero == Hero.Standing) { landed = probe; break; }
                    }
                    if (landed != null) yield return Make(n, landed, act, t);
                    if (touch < 0) continue;
                    act.pressAt = touch - 0.08f;                       // a normal catch, on purpose not a perfect one
                    if (act.pressAt < 0.02f) act.pressAt = touch + 0.07f;
                    World c = fly.Clone(); t = World.Dt;
                    bool ok = false, pressed = false;
                    while (t < 1.6f)
                    {
                        if (!pressed && t >= act.pressAt) { c.Press(c.time, 90, 160); pressed = true; }
                        c.Step(); t += World.Dt;
                        if (c.phase != Phase.Playing) { ok = c.phase == Phase.Won; break; }
                        if (Done(c, goalY)) { ok = true; break; }
                        if (c.hero == Hero.Attached || c.hero == Hero.Standing) { ok = true; break; }
                    }
                    if (ok) { c.Release(c.time, 90, 160); yield return Make(n, c, act, t); }
                }
            }
        }

        Node Make(Node from, World w, Act act, float t)
        {
            w.quiet = true; w.events.Clear();
            var n = new Node { w = w, from = from, act = act, t = from.t + act.wait + t };
            n.f = n.t + Guess(w, w.level.lineY[Math.Min(w.level.stages + 1, w.stage + 1)]);
            return n;
        }

        /// Press, drag and let go, all with the same finger maths as a real player.
        public static void Throw(World w, float angle, float power, double delay)
        {
            float len = w.T.dragNone + (w.T.dragFull - w.T.dragNone) * power + 0.001f, s = w.T.dragToward ? 1 : -1;
            float fx = 90 + s * len * (float)Math.Cos(angle * Math.PI / 180), fy = 160 + s * len * (float)Math.Sin(angle * Math.PI / 180);
            double at = w.time + delay;
            if (!w.held) w.Press(at, 90, 160); else { fx += w.anchorX - 90; fy += w.anchorY - 160; }
            w.Move(at, fx, fy);
            w.Release(at + 0.0001, fx, fy);
        }
    }
}
