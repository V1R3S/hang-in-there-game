using UnityEngine;

namespace Slap
{
    /// Shows the level: one drawing per block, shadows, walls, lines, spikes, bombs, fire and rocks. Reads the simulation, never changes it.
    public class LevelView : MonoBehaviour
    {
        class Item { public Transform t; public SpriteRenderer r, shadow, fuse, spark; public Vector3 home; public float jump, jumpV, pop = 1, flash; public bool shown = true; }
        public float reveal = 1; float shownReveal = 1; SpriteRenderer deadLine; float deadA; SpriteRenderer[] lines; World w; Item[] items; SpriteRenderer[] spikes; float[] spikeT; int[] spikeBox; SpriteRenderer[] rocks, fires, cores, marks; Sprite[] flames, coreF; readonly int[] rockLook = new int[6]; string[] spikeName;
        public float DeadAlpha => deadA;                           // how strongly the dead line is drawn now
        const float TopShift = .75f;                               // he stands in the middle of the bright top face

        public void Build(World world)
        {
            w = world; Level L = w.level; items = new Item[L.boxes.Length];
            for (int i = 0; i < L.boxes.Length; i++)
            {
                Box b = L.boxes[i]; var it = items[i] = new Item(); string n;
                if (b.kind == Kind.Wall) { bool left = b.x0 < 50; int k = Mathf.RoundToInt((b.y0 - L.bottomY) / 80f) % 9; n = (left ? "wl" : "wr") + k; it.home = U.Pos(left ? 0 : b.x0, b.y1); }
                else { n = (b.practice ? "p" : "b") + (int)b.x0 + "_" + (int)b.y1; it.home = U.Pos(b.x0, b.y1 - TopShift); }
                it.r = Art.Make(n, transform, b.kind == Kind.Wall ? -10 : 0); it.t = it.r.transform; it.t.localPosition = it.home; LineBoil.Add(it.r, n);
                if (b.kind == Kind.Bomb) { it.r.color = InkSplash.BombRed; }
                string s = (b.practice ? "t" : "s") + (int)b.x0 + "_" + (int)b.y1;
                if (b.kind != Kind.Wall && Art.Get(s) != null) { it.shadow = Art.Make(s, transform, -20); it.shadow.transform.localPosition = it.home; }
                if (b.kind == Kind.Bomb)
                {
                    it.fuse = Art.Make("fuse", it.t, 3); it.fuse.transform.localPosition = new Vector3(b.W / 2 * U.K + 5 / 32f, -3 / 32f); LineBoil.Add(it.fuse, "fuse");
                    it.spark = Art.Make("spark", it.fuse.transform, 4, Art.Ink); it.spark.color = InkSplash.Pens[2].paint2; it.spark.transform.localPosition = new Vector3(8, 14) / 32f; LineBoil.Add(it.spark, "spark"); it.spark.enabled = false;
                }
            }
            lines = new SpriteRenderer[L.stages]; for (int s = 2; s <= L.stages + 1; s++) { var g = Art.Make("goal", transform, -5); g.transform.localPosition = new Vector3(-360f / 32, L.lineY[s] * U.K); LineBoil.Add(g, "goal"); lines[s - 2] = g; }
            // pale things far away

            spikes = new SpriteRenderer[2]; spikeT = new float[2]; spikeBox = new int[2]; spikeName = new string[2];
            for (int i = 0; i < 2; i++) { spikes[i] = Art.Make("spikes10", transform, 12); spikes[i].enabled = false; }
            rocks = new SpriteRenderer[w.rocks.Length]; for (int i = 0; i < rocks.Length; i++) { rocks[i] = Art.Make("rock0", transform, 4); rocks[i].enabled = false; rockLook[i] = i % 3; }
            fires = new SpriteRenderer[w.fires.Length]; cores = new SpriteRenderer[fires.Length];
            for (int i = 0; i < fires.Length; i++) { fires[i] = Art.Make("flame0", transform, 6); fires[i].color = InkSplash.Fire; cores[i] = Art.Make("core0", fires[i].transform, 7); cores[i].color = InkSplash.FireCore; fires[i].enabled = cores[i].enabled = false; }
            marks = new SpriteRenderer[3]; for (int i = 0; i < 3; i++) { marks[i] = Art.Make("marker", transform, 40); marks[i].color = InkSplash.Fire; LineBoil.Add(marks[i], "marker"); marks[i].enabled = false; }
            deadLine = Art.Make("rule", transform, 30, Art.Ink); deadLine.enabled = false; deadLine.transform.localScale = new Vector3(704f / 240f, 1.5f, 1);
            flames = new Sprite[4]; coreF = new Sprite[4]; for (int i = 0; i < 4; i++) { flames[i] = Art.Get("flame" + i); coreF[i] = Art.Get("core" + i); }
        }

        public void SpikeOut(int box, int face)
        {
            int k = spikes[0].enabled ? 1 : 0; Box b = w.level.boxes[box]; int n = Mathf.RoundToInt((face == 0 ? b.W : b.H) / 8); string name = "spikes" + n;
            spikes[k].enabled = true; spikeT[k] = 0; spikeBox[k] = box; spikeName[k] = name; LineBoil.Add(spikes[k], name); Transform t = spikes[k].transform; float x = b.x0, y = b.y1;
            if (b.kind == Kind.Wall) { x = b.x0 < 50 ? b.x1 : b.x0; }
            if (face == 0) { t.localPosition = U.Pos(b.x0, b.y1); t.localRotation = Quaternion.identity; }
            else if (face > 0) { t.localPosition = U.Pos(b.x1, b.y1); t.localRotation = Quaternion.Euler(0, 0, -90); }
            else { t.localPosition = U.Pos(b.x0, b.y0); t.localRotation = Quaternion.Euler(0, 0, 90); }
        }
        public void ResetAll() { foreach (var s in spikes) s.enabled = false; }
        public void BombGone(int i) { items[i].shown = false; }
        public void BombBack(int i) { items[i].shown = true; items[i].pop = 0; }
        public void Beep(int i) { items[i].flash = 1; items[i].jumpV = 40; }
        /// a block sinks a little when he lands on it
        public void Bump(int i, float force) { if (i >= 0 && i < items.Length && items[i].shadow != null) items[i].jumpV -= force; }
        public Vector3 FuseEnd(int i) { return items[i].spark.transform.position; }

        void LateUpdate()
        {
            if (w == null) return;
            float dt = Clock.Dt * Game.I.speed, now = Clock.Now; bool fade = reveal < 1 || shownReveal < 1; shownReveal = reveal;
            if (fade) foreach (var l in lines) l.color = new Color(1, 1, 1, reveal);
            for (int i = 0; i < items.Length; i++)
            {
                Item it = items[i]; BoxState s = w.state[i]; Kind kind = w.level.boxes[i].kind;
                bool show = (kind != Kind.Bomb || s.gone <= 0 && it.shown) && (w.practice || !w.level.boxes[i].practice);
                if (kind == Kind.Bomb && s.gone <= 0 && !it.shown) { it.shown = true; it.pop = 0; show = w.practice || !w.level.boxes[i].practice; }
                if (it.r.enabled != show) { it.r.enabled = show; if (it.shadow) it.shadow.enabled = show; if (it.fuse) it.fuse.enabled = show; }
                Vector3 p = it.home; float dark = 0;
                if (it.jump != 0 || it.jumpV != 0) { it.jumpV += (-it.jump * 900 - it.jumpV * 26) * dt; it.jump += it.jumpV * dt; if (Mathf.Abs(it.jump) < .01f && Mathf.Abs(it.jumpV) < .1f) it.jump = it.jumpV = 0; p.y += it.jump / 32f; }
                if (s.timer >= w.T.spikeWarn && w.section == 1)
                {
                    float k = Mathf.InverseLerp(w.T.spikeWarn, w.T.spikeTime, s.timer); float amp = Mathf.Lerp(.8f, 2.4f, k) / 32f;
                    p += new Vector3(Random.Range(-amp, amp), Random.Range(-amp, amp) * .6f); dark = Mathf.Repeat(s.timer * Mathf.Lerp(4, 11, k), 1) < .5f ? 1 : 0;
                }
                it.t.localPosition = p;
                if (kind == Kind.Bomb)
                {
                    if (it.pop < 1) { it.pop = Mathf.Min(1, it.pop + dt / .16f); float q = it.pop; it.t.localScale = Vector3.one * (q < 1 ? q * (1 + (1 - q) * .9f) : 1); } else it.t.localScale = Vector3.one;
                    it.flash = Mathf.Max(0, it.flash - dt * 5); bool lit = s.fuse > 0; it.spark.enabled = lit && show;
                    float f = it.flash; if (lit && s.fuse <= w.T.blastWindow) f = Mathf.Repeat(s.fuse * 11, 1) > .5f ? 1 : .25f;
                    it.r.color = Color.Lerp(InkSplash.BombRed, new Color(1, .92f, .9f), f);
                    if (lit) it.spark.transform.localScale = Vector3.one * (1 + .35f * Mathf.Sin(now * 40));
                }
                else if (s.timer > 0) { it.r.sharedMaterial = dark > 0 ? Art.Pressed : Art.Paint; it.r.color = dark > 0 ? new Color(1, 0, 0, 1) : Color.white; }
                else if (it.r.sharedMaterial != Art.Paint) { it.r.sharedMaterial = Art.Paint; it.r.color = Color.white; }
                if (fade && kind != Kind.Wall && !w.level.boxes[i].practice && w.level.boxes[i].y1 > World.PracticeY) { Color c = it.r.color; c.a = reveal; it.r.color = c; if (it.fuse) it.fuse.color = new Color(1, 1, 1, reveal); }      // in the menu the level is not drawn yet
            }
            for (int i = 0; i < 2; i++)
            {
                if (!spikes[i].enabled) continue; spikeT[i] += dt; float T = w.T.spikeOut, k = spikeT[i] < .05f ? spikeT[i] / .05f * 1.12f : spikeT[i] < T ? 1 : 1 - (spikeT[i] - T) / .08f;
                if (k <= 0) { spikes[i].enabled = false; continue; }
                spikes[i].transform.localScale = new Vector3(1, k, 1);
            }
            // the red line: under it he is lost. It shows only while the picture has gone down after him
            { float want = w.phase == Phase.Playing && !w.practice && Game.I.screen != Game.Screen.Menu ? Mathf.Clamp01((w.camHigh - w.camY - 3) / 22f) : w.phase == Phase.Dying && w.cause == Cause.Fall ? deadA : 0; deadA = Mathf.MoveTowards(deadA, want, Clock.Dt * 5); deadLine.enabled = deadA > .01f; Color c = InkSplash.Red; c.a = deadA * .9f; deadLine.color = c; deadLine.transform.localPosition = U.Pos(Level.Inner0, w.DeathLine) + new Vector3(0, 0, 0); deadLine.transform.localScale = new Vector3((Level.Inner1 - Level.Inner0) * 4 / 240f, 1.5f, 1); }
            for (int i = 0; i < rocks.Length; i++)
            {
                Rock r = w.rocks[i]; rocks[i].enabled = r.alive; if (!r.alive) continue;
                { Sprite[] rf = Art.Frames(RockName[rockLook[i]]); if (rf.Length > 0) rocks[i].sprite = rf[LineBoil.Frame % rf.Length]; } float sh = r.crumble > 0 && r.crumble < .7f ? 1.2f / 32f : 0;
                rocks[i].transform.localPosition = U.Pos(r.x, r.y - w.T.rockSpeed * Game.I.left - World.RockH / 2 - .5f) + new Vector3(Random.Range(-sh, sh), Random.Range(-sh, sh));
            }
            int fr = (int)(now * 11);
            for (int i = 0; i < fires.Length; i++)
            {
                Fire f = w.fires[i]; fires[i].enabled = cores[i].enabled = f.alive; if (!f.alive) continue;
                fires[i].sprite = flames[(fr + i) % 4]; cores[i].sprite = coreF[(fr + i) % 4]; fires[i].transform.localPosition = U.Pos(f.x, f.y - w.T.fireSpeed * Game.I.left);
                if (dt > 0 && Random.value < dt * 9) Effects.I.Emit("drop" + Random.Range(0, 4), new Vector2(f.x + Random.Range(-3, 3), f.y + 13), new Vector2(Random.Range(-6, 6), 10), .5f, .5f, .15f, 0, 0, Random.value < .5f ? InkSplash.Fire : InkSplash.FireCore, false, 5);
            }
            for (int i = 0; i < 3; i++)
            {
                bool on = w.Marker(i, out float x, out float left); marks[i].enabled = on && Mathf.Repeat(left * 7.5f, 1) > .38f;
                if (on) { marks[i].transform.position = U.Pos(x, w.camY + World.ScreenH - 1) + (Vector3)(Effects.I.Shake / 32f); }
            }
        }
        static readonly string[] RockName = { "rock0", "rock1", "rock2" };
        public string RockSprite(int i) => RockName[rockLook[i]];
    }
}
