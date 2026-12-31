using UnityEngine;

namespace Slap
{
    /// Chooses the pose and the mood of the stickman from what the simulation says.
    public class HeroView : MonoBehaviour
    {
        public StickmanRig rig; World w; Game g; PenLines dots; readonly StickmanRig[] ghosts = new StickmanRig[3]; readonly float[] ghostT = new float[3]; int ghost; float ghostNext; int ghostLeft;
        float squash, squashV, stateT, turn, open, climb = 9; Vector2 climbFrom, climbTo; const float Climb = .34f; Hero last; float idle; public float landK; public bool ReachNow { get; private set; }

        public void Build(World world)
        {
            g = Game.I; w = world;
            for (int i = 0; i < 3; i++) { ghosts[i] = StickmanRig.Make("ghost", transform.parent, 9); ghosts[i].Visible = false; }
            rig = StickmanRig.Make("rig", transform, 10);
            dots = new PenLines(); var o = new GameObject("Aim path"); o.transform.SetParent(transform.parent, false); o.AddComponent<MeshFilter>().sharedMesh = dots.mesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = Art.Line; r.sortingOrder = 13;
            line = new PenLines(); var o2 = new GameObject("Flight path"); o2.transform.SetParent(transform.parent, false); o2.AddComponent<MeshFilter>().sharedMesh = line.mesh; var r2 = o2.AddComponent<MeshRenderer>(); r2.sharedMaterial = Art.Line; r2.sortingOrder = -4;
        }
        public void Squash(float v) { squashV += v; }
        float cheer = 9;
        /// he crossed a line: both arms go up for a moment, in the middle of the flight
        public void Cheer() { cheer = 0; }
        /// every throw leaves a thin line on the paper: the way he flew. The last ones stay, so the page shows the climb. A blast leaves a red one
        public void Trail(int n) { flight++; blast = n > 6; lastAt = new Vector2(-999, 0); }
        readonly System.Collections.Generic.List<Vector4> path = new System.Collections.Generic.List<Vector4>(700); PenLines line; int flight; bool blast; Vector2 lastAt; int drawn = -1;
        const int Keep = 9;
        public void ClearTrail() { path.Clear(); drawn = -1; line.Clear(); line.Apply(); }
        public void Snap() { squash = squashV = 0; turn = 0; rig.Pose(StickPose.Idle(0), 1, 1); foreach (var x in ghosts) x.Visible = false; ghostLeft = 0; }

        void LateUpdate()
        {
            if (w == null) return;
            float dt = Clock.Dt * g.speed, t = Clock.Now; bool alive = w.phase != Phase.Dying && w.phase != Phase.Dropping; rig.Visible = alive && g.ShowHero;
            Vector2 p = g.HeroNow(); if (w.hero != last) { if (w.hero == Hero.PullingUp) { climb = 0; climbFrom = new Vector2(w.pullFromX, w.pullFromY); climbTo = new Vector2(w.pullToX, w.pullToY); } last = w.hero; stateT = 0; } stateT += dt; climb += dt; cheer += dt;
            // pulling himself up takes 0.12 s in the rules, so the controls stay quick. The eye gets 0.34 s to see him climb
            bool dragging = w.Aim(out _, out _, out _, out _);      // a held finger alone is not aiming yet
            bool climbing = climb < Climb && alive && !dragging && (w.hero == Hero.PullingUp || w.hero == Hero.Standing && Mathf.Abs(w.x - climbTo.x) < 1 && Mathf.Abs(w.y - climbTo.y) < 1);
            if (!climbing) climb = 9;
            float ck = Mathf.Clamp01(climb / Climb);
            if (climbing) { float up = Mathf.SmoothStep(0, 1, ck / .62f), over = Mathf.SmoothStep(0, 1, (ck - .42f) / .58f); p = new Vector2(Mathf.Lerp(climbFrom.x, climbTo.x, over), Mathf.Lerp(climbFrom.y, climbTo.y, up)); }
            transform.localPosition = U.Pos(p.x, p.y);
            squashV += (-squash * 1300 - squashV * 46) * dt; squash = Mathf.Clamp(squash + squashV * dt, -.45f, .5f);        // back to normal in about 0.12 s
            StickPose q; Mood m = Mood.Calm; float mirror = w.facing, k = 1 - Mathf.Exp(-34 * dt), wantTurn = 0; bool aim = w.Aim(out float dx, out float dy, out float speed, out float power);
            ReachNow = false; float danger = Danger();
            if (w.phase == Phase.Won) { q = StickPose.Win(Clock.Now); m = Mood.Happy; mirror = 1; }
            else if (w.hero == Hero.Standing || w.hero == Hero.PullingUp)
            {
                landK = Mathf.Max(0, landK - dt * 7);
                if (aim) { if (Mathf.Abs(dx) > .05f) mirror = Mathf.Sign(dx); q = StickPose.Aim(new Vector2(dx * mirror, dy), power, t); m = Mood.Effort; }
                else if (climbing) { q = StickPose.PullUp(Mathf.SmoothStep(0, 1, ck)); m = Mood.Effort; mirror = Mathf.Sign(climbTo.x - climbFrom.x + .001f); k = 1 - Mathf.Exp(-22 * dt); }
                else if (g.screen == Game.Screen.Menu && stateT > .7f && w.vx == 0) { q = StickPose.Proud(t); mirror = 1; k = 1 - Mathf.Exp(-10 * dt); }
                else if (danger > 0) { q = StickPose.Nervous(t, danger); m = Mood.Scared; }
                else if (landK > .15f) q = StickPose.Land(landK);
                else if (w.phase == Phase.Ready && g.IdleTime > 3) { q = StickPose.Wave(t); m = Mood.Happy; mirror = 1; }
                else if (w.phase == Phase.Playing && !w.practice && w.clock > 3 && stateT > 1.6f && Mathf.Repeat(stateT, 2.8f) > 1.6f && Mathf.Repeat(stateT, 2.8f) < 2.5f) { q = StickPose.LookAtWatch(t); m = Mood.Worried; k = 1 - Mathf.Exp(-14 * dt); }      // standing around while the clock runs: he looks at his wrist
                else { q = StickPose.Idle(t); m = w.clock < 4 && w.phase == Phase.Playing ? Mood.Worried : Mood.Calm; if (w.phase == Phase.Playing && !w.practice && w.clock <= 3) { q.neck.x += Mathf.Sin(t * 55) * 1.8f; q.h1.x += Mathf.Sin(t * 49) * 2.5f; q.h2.x -= Mathf.Sin(t * 52) * 2.5f; m = Mood.Scared; } }      // the last three seconds: he shakes
            }
            else if (w.hero == Hero.Attached)
            {
                mirror = w.wallSide;
                if (stateT < .2f) k = 1 - Mathf.Exp(-15 * dt);      // he settles into hanging, he does not snap
                if (aim) { q = StickPose.HangAim(new Vector2(dx * mirror, dy), power, t); m = Mood.Effort; } else { q = StickPose.Hang(t, Mathf.Clamp01(w.stateTime - .5f)); { float sw = 1 - Mathf.Clamp01(stateT / .22f); sw *= sw; q.hip.x -= 9 * sw; q.f1 += new Vector2(-30 * sw, 16 * sw); q.f2 += new Vector2(-34 * sw, 24 * sw); }      // his legs still swing out from the flight, then he hangs (ChatGPT's animation guide: 0, 80, 200 ms)
                    m = danger > 0 ? Mood.Scared : w.stateTime > .7f ? Mood.Worried : Mood.Calm; }
                if (danger > 0) q.neck.x += Mathf.Sin(t * 50) * 2;
                if (w.OnOuterWall && !aim) { m = Mood.Scared; q.f1 += new Vector2(Mathf.Sin(t * 26) * 9, Mathf.Cos(t * 26) * 8); q.f2 += new Vector2(-Mathf.Sin(t * 26) * 9, -Mathf.Cos(t * 26) * 8); }      // the outer wall is slippery: his feet scrabble
            }
            else
            {
                ReachNow = w.CatchPossible();
                if (w.hero == Hero.Slipping) { q = StickPose.Slip(t); m = Mood.Dizzy; k = 1 - Mathf.Exp(-50 * dt); }
                else if (ReachNow) { q = StickPose.Reach(t); m = Mood.Effort; }
                else if (cheer < .55f) { q = StickPose.Win(t); m = Mood.Happy; }
                else if (w.vy > 30) { q = StickPose.Rise(t); m = w.vy > 440 ? Mood.Scared : Mood.Calm; wantTurn = Mathf.Clamp(-w.vx / 520f, -.6f, .6f); }
                else { q = StickPose.Fall(t); m = w.vy < -150 ? Mood.Scared : Mood.Worried; }
            }
            open = Mathf.MoveTowards(open, ReachNow ? 1 : 0, dt * 14); rig.openHands = open;
            turn = Mathf.Lerp(turn, wantTurn, 1 - Mathf.Exp(-20 * dt)); rig.mood = m; rig.sweat = Mathf.MoveTowards(rig.sweat, alive && w.phase == Phase.Playing && !w.practice && (danger > .1f || w.clock < 3 || w.hero == Hero.Attached && stateT > .06f && stateT < .5f) && w.surface >= 0 ? 1 : 0, dt * 7);
            rig.Pose(q, k, mirror, turn, 1 - squash * .7f, 1 + squash);
            for (int i = 0; i < 3; i++) { if (!ghosts[i].Visible) continue; ghostT[i] -= dt; ghosts[i].ghost = Mathf.Max(.02f, ghostT[i] * 1.9f); if (ghostT[i] <= 0) ghosts[i].Visible = false; }
            ghostNext -= dt; if (ghostLeft > 0 && ghostNext <= 0 && alive && dt > 0)
            {
                ghostLeft--; ghostNext = .045f; StickmanRig h = ghosts[ghost]; for (int i = 0; i < rig.J.Length; i++) h.J[i] = rig.J[i]; h.mood = rig.mood; h.look = rig.look; h.transform.localPosition = transform.localPosition; h.Visible = true; ghostT[ghost] = .24f; h.ghost = .45f; ghost = (ghost + 1) % 3;
            }
            if (alive && g.screen != Game.Screen.Pause && (w.hero == Hero.Flying || w.hero == Hero.Slipping) && flight > 0)
            {
                Vector2 at = new Vector2(p.x, p.y + World.BodyH * .5f);
                if ((at - lastAt).sqrMagnitude > 9) { if (path.Count > 680) path.RemoveRange(0, 80); path.Add(new Vector4(at.x, at.y, flight, blast ? 1 : 0)); lastAt = at; }
            }
            if (path.Count != drawn || (path.Count > 0 && flight != shownFlight))
            {
                drawn = path.Count; shownFlight = flight; line.Clear(); int first = 0;
                for (int i = 1; i <= path.Count; i++)
                {
                    if (i < path.Count && path[i].z == path[first].z) continue;
                    // one flight = one stroke of a ballpoint pen: it starts thin, presses down, and runs out thin
                    int n = i - first; float age = (flight - path[first].z) / Keep;
                    if (age < 1 && n > 1) for (int j = first + 1; j < i; j++)
                    {
                        Vector4 a = path[j - 1], b = path[j]; float u = (j - first) / (float)n, press = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(u * 1.12f) * Mathf.PI), .55f);
                        byte al = (byte)(255 * (1 - age) * (1 - age) * (.45f + .55f * press)); Color32 c = b.w > 0 ? new Color32(229, 56, 59, (byte)(al * .7f)) : new Color32(100, 0, 0, al);
                        line.Line((Vector2)(U.Pos(a.x, a.y) * 32), (Vector2)(U.Pos(b.x, b.y) * 32), .8f + 1.25f * press, c);
                    }
                    first = i;
                }
                line.Apply();
            }
            // dotted line: the first part of the flight
            dots.Clear();
            if (aim && alive)
            {
                float sh = power >= 1 ? 1.2f : 0; float x = p.x + (w.hero == Hero.PullingUp ? w.pullToX - w.x : 0);
                for (int i = 1; i <= 6; i++) { float s = i * .036f; Vector3 c = U.Pos(x + dx * speed * s, p.y + 10 + dy * speed * s - .5f * w.T.gravity * s * s) * 32; Vector2 head = (Vector2)transform.localPosition * 32 + rig.J[StickmanRig.Head] * StickmanRig.Size; if (Vector2.Distance(c, head) < 17 || c.y < head.y && Mathf.Abs(c.x - transform.localPosition.x * 32) < 13) continue;      // never on top of him
                     float r = 4.3f - i * .34f; Vector2 o = Random.insideUnitCircle * sh; dots.Dot((Vector2)c + o, r + 2f, r + 2f, PenLines.Paper); dots.Dot((Vector2)c + o, r, r, w.BlastReady ? new Color32(229, 56, 59, 255) : PenLines.Ink); }
            }
            dots.Apply();
        }

        int shownFlight;
        /// 0 = safe, up to 1 = the surface under him is about to kill him
        float Danger()
        {
            if (w.surface < 0 || w.phase != Phase.Playing) return 0;
            if (w.surface >= World.RockBase) return w.rocks[w.surface - World.RockBase].crumble < .6f ? .7f : 0;
            BoxState s = w.state[w.surface]; if (s.fuse > 0) return Mathf.Clamp01(1.2f - s.fuse / w.T.fuse); return s.timer >= w.T.spikeWarn ? Mathf.InverseLerp(w.T.spikeWarn - .4f, w.T.spikeTime, s.timer) : 0;
        }
    }
}
