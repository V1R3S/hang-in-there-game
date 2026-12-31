using UnityEngine;

namespace Slap
{
    /// For everything that happens in the simulation: the right effect, sound, shake and freeze. One place to change them all.
    public class Director
    {
        readonly Game g; readonly Ragdoll[] dolls = new Ragdoll[2]; int doll; float slideDust, crumbT; bool dropShown;
        public Director(Game game) { g = game; for (int i = 0; i < 2; i++) dolls[i] = Ragdoll.Make(null); }
        static Vector2 V(float x, float y) => new Vector2(x, y);
        static readonly string[] ZoneName = { "", "KEEP MOVING", "BOMBS", "FIRE" };
        public void Reset() { foreach (var d in dolls) d.Hide(); g.level.ResetAll(); Sfx.Slide(0); g.fx.Clear(); g.hero.ClearTrail(); }

        public void On(Event e)
        {
            Effects fx = g.fx; World w = g.world; Vector2 p = V(e.x, e.y); Color inkC = InkSplash.I.InkNow; Kind kind = e.box >= 0 && e.box < w.level.boxes.Length ? w.level.boxes[e.box].kind : Kind.Rock;
            switch (e.type)
            {
                case Ev.StartPress: break;
                case Ev.Throw: Sfx.Play("throw", .5f + .5f * e.value, .9f + .25f * e.value); fx.Dust(p, V(-Mathf.Sign(w.vx) * .8f, .1f), 3 + (int)(e.value * 3), 40); g.hero.Squash(6 + 6 * e.value); g.hero.Trail(3); g.level.Bump(e.box, 30 + 50 * e.value); break;
                case Ev.BlastThrow: Sfx.Play("blast_throw"); fx.ShakeIt(16, .25f); g.hero.Squash(16); g.hero.Trail(12); g.Freeze(.045f); for (int i = 0; i < 8; i++) fx.Emit("speed" + i % 3, p + V(Random.Range(-8, 8), 10 + Random.Range(-8, 8)), V(w.vx, w.vy) * .35f, .3f, 1.2f, .5f, 0, 0, InkSplash.BombRed, true, 9, 3, Mathf.Atan2(w.vy, w.vx) * Mathf.Rad2Deg); break;
                case Ev.Land: { float f = Mathf.Clamp01(e.value); Sfx.Play(f > .75f ? "land_hard" : "land_soft", .45f + .5f * f); int n = 2 + (int)(f * 4); fx.Dust(p + V(-4, 0), V(-1, .15f), n, 26 + 40 * f); fx.Dust(p + V(4, 0), V(1, .15f), n, 26 + 40 * f); g.hero.Squash(-5 - 9 * f); g.hero.landK = f; g.level.Bump(e.box, 40 + 130 * f); if (f > .6f) Motion(p + V(0, 2)); if (f > .85f) fx.ShakeIt(4, .1f); break; }
                case Ev.Catch: Sfx.Play("catch"); fx.Sparks(p); Grip(p); fx.Dust(p, V(-w.wallSide, .3f), 3, 24); g.hero.Squash(-3); break;
                case Ev.PerfectCatch: Sfx.Play("catch_perfect", 1, 1, .01f); fx.Sparks(p); Grip(p); fx.Emit("ring0", p, Vector2.zero, .3f, .35f, 1.25f, 0, 0, inkC, true, 14); fx.Emit("burst" + Random.Range(0, 3), p, Vector2.zero, .2f, .4f, 1.1f, 0, 0, inkC, true, 14); fx.Dust(p, V(-w.wallSide, .3f), 4, 30); g.Freeze(.03f); break;
                case Ev.EdgeCatch: g.level.Bump(e.box, 50); break;
                case Ev.Bounce: fx.Dust(p + V(0, -8), V(-Mathf.Sign(w.vx) * -1, 0), 2, 20); break;
                case Ev.Slip: Sfx.Play("slip"); Motion(V(w.x, w.y + 17)); break;
                case Ev.Whiff: Sfx.Play("whiff"); Motion(p); fx.Emit("puff" + Random.Range(0, 4), p + V(0, 4), V(0, 10), .3f, .25f, .6f); break;
                case Ev.Bonk: Sfx.Play("land_soft", .8f, .7f); fx.Crumbs(p, 4, 5); g.hero.Squash(-9); break;
                case Ev.SpikeWarn: Sfx.Play("spike_warn"); break;
                case Ev.SpikeOut: Sfx.Play("spike_out"); g.level.SpikeOut(e.box, (int)e.value); fx.ShakeIt(10, .2f); break;
                case Ev.FuseLit: Sfx.Play("bomb_beep", .5f, .8f, 0); break;
                case Ev.BombBeep: Sfx.Play("bomb_beep", .8f, .85f + .2f * e.value, 0); g.level.Beep(e.box); break;
                case Ev.BombBoom: Boom(p, e.box); break;
                case Ev.BombBack: g.level.BombBack(e.box); Sfx.Play("land_soft", .4f, 1.3f); break;
                case Ev.FireWarn: break;
                case Ev.FireFall: Sfx.Play("fire_warn", .5f); break;
                case Ev.FireHit: if (p.y > w.camY - 10) { Sfx.Play("fire_hit", .6f); fx.Drops(p, 7, 55, InkSplash.Fire); fx.Drops(p, 3, 40, InkSplash.FireCore); fx.Emit("puff" + Random.Range(0, 4), p + V(0, 4), V(0, 16), .45f, .5f, 1.1f); } break;
                case Ev.RockGrab: fx.Crumbs(p, 3, 8); break;
                case Ev.RockBreak: if (p.y > w.camY - 10) { Sfx.Play("rock_break", .7f); fx.Bits(p, 4, 70, "rockbit", 4); fx.Dust(p, Vector2.up, 4, 20); } break;
                case Ev.LineCrossed: SaveBest(); Sfx.Play("line_cross", e.value == 5 ? .6f : 1, 1, 0); if (e.value == 5) { g.hud.Plus(); g.hud.Gain(); g.hero.Cheer(); } else if (e.value < 4) { g.hud.Plus(); g.hud.Gain(); g.hero.Cheer(); InkSplash.I.Flood(w.stage, U.Pos(e.x, e.y)); fx.ShakeIt(5, .12f); fx.Drops(p, 10, 110, e.value >= 1 ? InkSplash.Pens[(int)e.value].paint : InkSplash.Stage[Mathf.Min(w.stage, 8)].ink); if (e.value >= 1) g.hud.Zone(ZoneName[(int)e.value]); } break;
                case Ev.Tick: Sfx.Play("clock_tick_" + (int)e.value, .8f, 1, 0); g.hud.Tick(); break;
                case Ev.Died: Died((Cause)(int)e.value); break;
                case Ev.HeartLost: g.hud.Break((int)e.value); Sfx.Play("heart_break", .8f); break;
                case Ev.Respawn: g.hero.Snap(); g.hud.ShowHearts(); g.level.ResetAll(); fx.Dust(p, Vector2.up, 4, 22); g.hero.Squash(-12); Back(p + V(0, 8)); break;
                case Ev.DropStart: { g.ghost.Keep(); bool best = newBest; newBest = false; if (best) Sfx.Play("new_best"); float all = w.level.TotalHeight / Chalk.Metre; g.hud.Big(Mathf.FloorToInt(e.value * all + .001f).ToString(), best ? "METRES. NEW BEST" : "METRES. BEST " + Mathf.FloorToInt(SaveData.bestPart * all + .001f), "", null); break; }
                case Ev.NewRun: g.hud.HideBig(); InkSplash.I.Set(1); g.level.ResetAll(); g.hero.Snap(); g.hero.ClearTrail(); g.hud.ShowHearts(); winT = 0; newBest = false; break;
                case Ev.Win: g.ghost.Keep(); Win(e.value); break;
            }
        }
        /// he is back: the wet pen runs over the page again from where he stands, a ring opens around him, and a few strokes come down on him
        void Back(Vector2 p)
        {
            Effects fx = g.fx; Color c = InkSplash.I.InkNow; InkSplash.I.Flood(InkSplash.I.section, U.Pos(p.x, p.y)); Sfx.Play("land_soft", .5f, 1.25f);
            fx.Emit("ring0", p, Vector2.zero, .34f, .3f, 1.5f, 0, 0, c, true, 14); fx.Emit("burst" + Random.Range(0, 3), p, Vector2.zero, .22f, .4f, 1.15f, 0, 0, c, true, 14);
            for (int i = -1; i <= 1; i++) fx.Emit("speed" + (i + 1), p + V(i * 7, 34 + Random.Range(0, 10)), V(0, -150), .2f, .5f, .3f, 0, 0, c, true, 14, 0, 90);
        }
        /// where his hand held on, a small scratch stays on the wall for a moment
        void Grip(Vector2 p) { g.fx.Emit("speed" + Random.Range(0, 3), p + V(0, 3), Vector2.zero, 1.5f, .3f, .3f, 0, 0, InkSplash.I.InkNow, true, 2, 0, 90 + Random.Range(-8, 8), .55f); }
        void Motion(Vector2 p) { g.fx.Emit("speed0", p + V(-6, 0), V(-14, 8), .22f, .28f, .2f, 0, 0, InkSplash.I.InkNow, true, 14, 0, 150); g.fx.Emit("speed1", p + V(6, 0), V(14, 8), .22f, .28f, .2f, 0, 0, InkSplash.I.InkNow, true, 14, 0, 30); }

        void Boom(Vector2 p, int box)
        {
            g.level.BombGone(box); if (p.y < g.world.camY - 30 || p.y > g.world.camY + World.ScreenH + 30) return; Effects fx = g.fx; Sfx.Play("bomb_boom");
            fx.Emit("splash" + Random.Range(0, 3), p, Vector2.zero, .75f, .35f, 1.15f, 0, 0, InkSplash.BombRed, false, 7, 0, Random.Range(0, 360)); fx.Emit("burstbig" + Random.Range(0, 2), p, Vector2.zero, .26f, .4f, 1.25f, 0, 0, InkSplash.Pens[2].paint2, true, 9);
            fx.Bits(p, 9, 150); fx.Drops(p, 8, 170, InkSplash.BombRed); for (int i = 0; i < 5; i++) fx.Emit("puff" + i % 4, p + Random.insideUnitCircle * 14, Random.insideUnitCircle * 34 + V(0, 14), Random.Range(.4f, .75f), .7f, 1.3f, 0, Random.Range(-60, 60), null, false, 8, 2); fx.ShakeIt(12, .22f);
        }

        void Died(Cause c)
        {
            World w = g.world; Effects fx = g.fx; Vector2 p = V(w.x, w.y); g.Freeze(.05f); g.Slow(.5f); Sfx.Slide(0); Sfx.Play("death_" + c.ToString().ToLowerInvariant(), .8f); fx.ShakeIt(c == Cause.Bomb || c == Cause.Clock ? 11 : 7, .16f); MusicSequencer.I?.SkipBeat();
            // how high he got is the score: it is saved at every death
            SaveBest();
            g.ZoomAt(w.x, c == Cause.Fall ? w.DeathLine : w.y + 10);
            Ragdoll d = dolls[doll]; doll = 1 - doll; d.Begin(c, g.hero.rig, p, V(w.vx, w.vy), w.facing, FloorUnder(p)); if (c != Cause.Fall) { fx.Bits(p + V(0, 8), 4, 80); fx.Dust(p + V(0, 8), Vector2.up, 3, 34); }
            if (c == Cause.Fall) { Vector2 cut = V(w.x, w.DeathLine); fx.Drops(cut, 12, 130, InkSplash.Red); fx.Emit("splash" + Random.Range(0, 3), cut, Vector2.zero, .7f, .16f, .5f, 0, 0, InkSplash.Red, false, 7, 0, Random.Range(0, 360)); fx.Emit("speed0", cut + V(-9, 0), V(-60, 0), .2f, .5f, .3f, 0, 0, InkSplash.Red, true, 14, 0, 180); fx.Emit("speed1", cut + V(9, 0), V(60, 0), .2f, .5f, .3f, 0, 0, InkSplash.Red, true, 14, 0, 0); }
            if (c == Cause.Clock) { Vector2 at = p + V(0, 8); Sfx.Play("bomb_boom", .7f); fx.Emit("splash" + Random.Range(0, 3), at, Vector2.zero, .75f, .28f, .95f, 0, 0, InkSplash.Red, false, 7, 0, Random.Range(0, 360)); fx.Emit("burstbig" + Random.Range(0, 2), at, Vector2.zero, .26f, .35f, 1.1f, 0, 0, InkSplash.Red, true, 9); fx.Drops(at, 9, 170, InkSplash.Red); for (int i = 0; i < 4; i++) fx.Emit("puff" + i % 4, at + Random.insideUnitCircle * 10, Random.insideUnitCircle * 30 + V(0, 14), Random.Range(.4f, .7f), .6f, 1.2f, 0, Random.Range(-60, 60), null, false, 8, 2); }
        }
        float FloorUnder(Vector2 p) { float y = -9999; Box[] all = g.world.level.boxes; for (int i = 0; i < all.Length; i++) { Box b = all[i]; if (g.world.state[i].gone <= 0 && p.x > b.x0 - 4 && p.x < b.x1 + 4 && b.y1 <= p.y + 3 && b.y1 > y) y = b.y1; } return y; }

        float winT, confT; bool newBest;
        /// The best height of this player. Saved at every death, every line, and when he pauses or leaves, so it is never lost.
        public void SaveBest() { World w = g.world; if (w.practice) return; float part = Mathf.Clamp01(w.highest / w.level.TotalHeight); if (part > SaveData.bestPart + .0001f) { SaveData.bestPart = part; SaveData.Save(); newBest = true; } }
        void Win(float time)
        {
            bool best = SaveData.bestTime <= 0 || time < SaveData.bestTime; if (best) SaveData.bestTime = time; SaveData.bestPart = 1; SaveData.Save(); Sfx.Play("win"); if (best) Sfx.Play("new_best", .7f); g.Slow(.5f); g.fx.ShakeIt(8, .2f); winT = 4; { Vector2 at = V(g.world.x, g.world.y + 8); Color[] cs = { InkSplash.BombRed, InkSplash.Fire, InkSplash.Pens[2].pale, InkSplash.Pens[3].pale }; for (int i = 0; i < 34; i++) { float a = Random.Range(.5f, 2.64f), f = Random.Range(90f, 330f); g.fx.Emit(i % 3 == 0 ? "bit" + i % 6 : "confetti" + i % 6, at, V(Mathf.Cos(a), Mathf.Sin(a)) * f, Random.Range(1.1f, 2f), 1, 1, 300, Random.Range(-400, 400), cs[i % 4], false, 15, 1.2f); } } var c = System.Globalization.CultureInfo.InvariantCulture;
            g.hud.Big(time.ToString("0.00", c), best ? "NEW BEST" : "BEST " + SaveData.bestTime.ToString("0.00", c), "PRESS TO CLIMB AGAIN", null, 190);
        }

        /// things that go on for a while
        public void Tick(float dt)
        {
            World w = g.world; if (dt <= 0) { Sfx.Slide(0); return; }
            bool slide = w.phase == Phase.Playing && w.hero == Hero.Attached && !w.aiming; float sp = slide ? Mathf.InverseLerp(w.T.slideSlow * .5f, w.T.slideFast, -w.vy) : 0; Sfx.Slide(sp);
            if (slide) { slideDust += dt * (4 + 18 * sp); if (slideDust > 1) { slideDust = 0; g.fx.Emit("dust" + Random.Range(0, 4), V(w.x + w.wallSide * 3, w.y + 14), V(-w.wallSide * 6, 12), .35f, .3f, .7f); } }
            if (w.phase == Phase.Playing && w.surface >= 0 && w.surface < World.RockBase && w.state[w.surface].timer >= w.T.spikeWarn) { crumbT += dt * 26; if (crumbT > 1) { crumbT = 0; Box b = w.level.boxes[w.surface]; if (b.kind == Kind.Wall) g.fx.Crumbs(V(w.x + w.wallSide * 3, w.y + Random.Range(-4, 16)), 1, 1); else g.fx.Crumbs(V(b.CX, b.y0), 1, b.W / 2); } }
            if (w.phase == Phase.Won) { confT += dt * 26; while (confT > 1) { confT--; Color[] c = { InkSplash.BombRed, InkSplash.Fire, InkSplash.Pens[2].pale, InkSplash.Pens[3].pale }; string n = Random.value < .4f ? "bit" + Random.Range(0, 6) : "confetti" + Random.Range(0, 6); g.fx.Emit(n, V(Random.Range(10, 166), w.camY + World.ScreenH + 8), V(Random.Range(-14, 14), Random.Range(-70, -30)), 2.6f, 1, 1, 40, Random.Range(-300, 300), c[Random.Range(0, 4)], false, 15); } }
        }
    }
}
