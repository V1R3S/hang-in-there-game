using System;
using System.Collections.Generic;
using Slap;

/// A pretend player. Looks a few throws ahead like the bot, but with slow and shaky hands.
/// It only gives a feeling for the difficulty. It is not a real person.
class Player
{
    public string name; public float react, angleError, powerError, pressError, lazy; public int depth = 1;
    readonly Random r; World w; readonly TuningData T;
    public Player(string name, float react, float angle, float power, float press, float lazy, int seed)
    { this.name = name; this.react = react; angleError = angle; powerError = power; pressError = press; this.lazy = lazy; r = new Random(seed); }

    float Gauss() => (float)(Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(6.2831853 * r.NextDouble()));

    public struct Result { public int section; public float left; public bool passed; public Cause cause; public float reached; }

    /// one life in one section, clock 10 (+ what is left)
    public Result Section(World start, int s, float clock)
    {
        w = start.Clone(); w.quiet = false; w.clock = clock; Bot.Wake(w);
        var res = new Result { section = s };
        float goal = w.level.lineY[s + 1]; int hearts = w.hearts;
        while (true)
        {
            // stand and think
            float think = Math.Max(.12f, react * (1 + .35f * Gauss()));
            for (float t = 0; t < think; t += World.Dt) { w.Step(); if (Over(goal, hearts, ref res)) return res; }
            if (w.surface < 0) { if (Fly(goal, hearts, -1, ref res)) return res; continue; }
            if (!Pick(goal, out float a, out float p, out bool catches)) { w.Step(); if (Over(goal, hearts, ref res)) return res; continue; }
            a = w.ClampAngle(a + Gauss() * angleError); p = Math.Clamp(p + Gauss() * powerError, .1f, 1f);
            Bot.Throw(w, a, p, 0); w.Step();
            if (Over(goal, hearts, ref res)) return res;
            if (Fly(goal, hearts, 0, ref res)) return res;
        }
    }

    // in the air: watch for a touch coming and press around it
    bool Fly(float goal, int hearts, float _, ref Result res)
    {
        double press = -1; bool planned = false; float air = 0;
        while (w.phase == Phase.Playing && w.hero != Hero.Standing && w.hero != Hero.Attached && w.hero != Hero.PullingUp)
        {
            if (!planned)
            {
                var look = w.Clone(); look.quiet = false; float t = 0;
                while (t < .16f) { look.events.Clear(); look.Step(); t += World.Dt; if (look.phase != Phase.Playing || look.hero == Hero.Standing) break; if (look.events.Exists(e => e.type == Ev.Bounce)) { planned = true; press = w.time + t + Gauss() * pressError; if (r.NextDouble() < lazy) press = -2; break; } }
            }
            if (press > 0 && w.time >= press) { w.Press(w.time, 90, 160); w.Release(w.time + World.Dt, 90, 160); press = -1; }
            w.Step(); air += World.Dt; w.events.RemoveAll(e => { if (e.type == Ev.Slip || e.type == Ev.Whiff) planned = false; return true; });
            if (Over(goal, hearts, ref res)) return true;
        }
        return Over(goal, hearts, ref res);
    }

    bool Over(float goal, int hearts, ref Result res)
    {
        res.left = w.clock; res.reached = w.highest;
        if (w.phase == Phase.Won || w.stage > res.section) { res.passed = true; if (w.phase != Phase.Won) res.left = w.clock - w.T.lineSeconds; return true; }
        if (w.phase == Phase.Dying || w.hearts < hearts) { res.cause = w.cause; return true; }
        return false;
    }

    static readonly float[] Powers = { .45f, .7f, .85f, 1f };
    // the best throw he can see: highest place after two throws, with a small dislike for risky ones
    bool Pick(float goal, out float angle, out float power, out bool catches)
    {
        float best = float.MinValue; angle = 90; power = 1; catches = false;
        foreach (var o in Options(w, 9))
        {
            float v = Value(o.w, goal);
            if (v < 1e6f && depth > 1)
            {
                float b2 = -200; var next = o.w.Clone(); for (int i = 0; i < 30; i++) next.Step();
                if (next.phase == Phase.Playing && next.surface >= 0) foreach (var q in Options(next, 14)) b2 = Math.Max(b2, Value(q.w, goal) - q.t * 25);
                v = .15f * v + .85f * b2;
            }
            v -= o.t * 25; if (o.press) v -= 6;
            v += (float)r.NextDouble() * 4;
            if (v > best) { best = v; angle = o.a; power = o.p; catches = o.press; }
        }
        return best > float.MinValue;
    }
    float Value(World e, float goal) => e.stage > w.stage || e.phase == Phase.Won ? 1e6f : e.y + (e.hero == Hero.Attached ? -14 : 0) + (e.surface >= 0 && e.surface < World.RockBase && e.level.boxes[e.surface].kind == Kind.Bomb ? -8 : 0);

    struct Opt { public World w; public float a, p, t; public bool press; }
    static IEnumerable<Opt> Options(World from, float stepA)
    {
        for (float a = 20; a <= 160; a += stepA)
        {
            if (from.ClampAngle(a) != a) continue;
            foreach (float p in Powers)
            {
                var c = from.Clone(); Bot.Throw(c, a, p, 0); c.Step();
                bool pressed = false; float t = 0;
                var probe = c.Clone(); probe.quiet = false; float touch = -1;
                int sec = from.stage;
                while (t < 1.3f) { probe.events.Clear(); probe.Step(); t += World.Dt; if (touch < 0 && probe.events.Exists(e => e.type == Ev.Bounce)) { touch = t; break; } if (probe.stage > sec || probe.phase != Phase.Playing || probe.hero == Hero.Standing) break; }
                if (touch < 0) { if (probe.phase == Phase.Won || probe.stage > sec || probe.hero == Hero.Standing) yield return new Opt { w = probe, a = a, p = p, t = t }; continue; }
                t = 0;
                while (t < 1.3f)
                {
                    if (!pressed && t >= touch - .06f) { c.Press(c.time, 90, 160); c.Release(c.time, 90, 160); pressed = true; }
                    c.Step(); t += World.Dt;
                    if (c.phase == Phase.Won || c.stage > sec || c.hero == Hero.Standing || c.hero == Hero.Attached) { yield return new Opt { w = c, a = a, p = p, t = t, press = true }; break; }
                    if (c.phase != Phase.Playing) break;
                }
            }
        }
    }
}
