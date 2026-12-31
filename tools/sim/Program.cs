using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using Slap;

// Runs the game rules without Unity.
//   check          the bot climbs every section with normal throws only
//   players [n]    pretend players with shaky hands, n tries per section
static class Program
{
    static int Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        var level = Level.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("SLAP_LEVEL") ?? Path.Combine(root, "game/Assets/Level/level.txt")));
        var T = ReadTuning(Path.Combine(root, "game/Assets/Resources/Tuning.asset"));
        foreach (string kv in (Environment.GetEnvironmentVariable("SLAP_TUNE") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)) { var p = kv.Split('='); object o = T; typeof(TuningData).GetField(p[0]).SetValue(o, float.Parse(p[1])); }      // try other numbers
        string cmd = a.Length > 0 ? a[0] : "check";
        if (cmd == "trace")
        {
            var w = new World(level, T); Bot.Throw(w, 60, 0.8f, 0);
            for (int i = 0; i < 100; i++) { w.Step(); foreach (var e in w.events) Console.WriteLine($"{i} {e.type} {e.x:0.0} {e.y:0.0}"); w.events.Clear(); if (i % 10 == 0) Console.WriteLine($"{i} {w.phase} {w.hero} {w.x:0.0} {w.y:0.0} v={w.vx:0},{w.vy:0} cam={w.camY:0} srf={w.surface}"); }
            return 0;
        }
        if (cmd == "check") return Check(level, T, root);
        if (cmd == "players") return Players(level, T, a.Length > 1 ? int.Parse(a[1]) : 100);
        return 2;
    }

    static int Check(Level level, TuningData T, string root)
    {
        int bad = 0;
        var log = new List<string>();
        for (int s = 1; s <= level.stages; s++)
        {
            var w = AtSection(level, T, s);
            var bot = new Bot();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var path = bot.Solve(w, level.lineY[s + 1], out Node best);
            if (path == null) { bad++; Console.WriteLine($"line {s} (zone {level.zone[s]}): NO WAY UP, {bot.trouble}"); }
            else Console.WriteLine($"line {s} (zone {level.zone[s]}, {level.lineY[s + 1] - level.lineY[s]:0} u): ok, {path.Count} throws, {best.t:0.0} s ({bot.looked} positions, {sw.ElapsedMilliseconds} ms)");
            for (Node n = best; n != null; n = n.from)
                log.Add($"{s} {n.w.x:0.0} {n.w.y:0.0} {n.w.hero} {n.w.surface} t={n.t:0.00} a={n.act.angle} p={n.act.power}");
        }
        Directory.CreateDirectory(Path.Combine(root, "tools/out"));
        File.WriteAllLines(Path.Combine(root, "tools/out/path.txt"), log);
        return bad;
    }

    /// The numbers Khaled can change in Unity, read from the asset file.
    static TuningData ReadTuning(string file)
    {
        var T = new TuningData(); object o = T;
        foreach (string line in File.ReadAllLines(file))
        {
            int c = line.IndexOf(':'); if (!line.StartsWith("    ") || c < 0) continue;
            var f = typeof(TuningData).GetField(line.Substring(0, c).Trim()); string v = line.Substring(c + 1).Trim();
            if (f == null) continue;
            f.SetValue(o, f.FieldType == typeof(float) ? float.Parse(v) : f.FieldType == typeof(int) ? int.Parse(v) : f.FieldType == typeof(bool) ? v == "1" : f.GetValue(o));
        }
        return T;
    }

    static int Players(Level level, TuningData T, int n)
    {
        var kinds = new (string, float, float, float, float, float, int)[] { ("good", .30f, 2.5f, .04f, .045f, .02f, 2), ("okay", .45f, 5f, .07f, .07f, .08f, 2), ("new", .75f, 9f, .12f, .10f, .2f, 1) };
        foreach (var (name, react, angle, power, press, lazy, depth) in kinds)
            for (int s = 1; s <= level.stages; s++)
            {
                string only = Environment.GetEnvironmentVariable("SLAP_LINES"); if (only != null && !("," + only + ",").Contains("," + s + ",")) continue;      // SLAP_LINES=1,2 looks at these lines only
                var res = new Player.Result[n];
                System.Threading.Tasks.Parallel.For(0, n, i => res[i] = new Player(name, react, angle, power, press, lazy, i * 7 + s) { depth = depth }.Section(AtSection(level, T, s), s, 10));
                int ok = 0; float left = 0, up = 0; var why = new SortedDictionary<string, int>();
                foreach (var q in res) { if (q.passed) { ok++; left += q.left; } else { why.TryGetValue(q.cause.ToString(), out int k); why[q.cause.ToString()] = k + 1; } up += (q.reached - level.lineY[s]) / (level.lineY[s + 1] - level.lineY[s]); }
                Console.WriteLine($"{name,-5} line {s} z{level.zone[s]}: gets through {100 * ok / n,3}% in one life, {(ok > 0 ? left / ok : 0):0.0} s left, average way up {100 * Math.Min(1, up / n):0}%   " + string.Join(" ", System.Linq.Enumerable.Select(why, k => $"{k.Key} {k.Value}")));
            }
        return 0;
    }

    static World AtSection(Level level, TuningData T, int s)
    {
        var w = new World(level, T);
        w.StartAt(s);
        return w;
    }
}
