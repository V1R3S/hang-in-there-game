using System;

namespace Slap
{
    public partial class World
    {
        /// Play one step of 1/120 second.
        public void Step()
        {
            double end = time + Dt;
            int used = 0;
            while (used < queue.Count && queue[used].time < end) { Handle(queue[used]); used++; }
            if (used > 0) queue.RemoveRange(0, used);

            phaseTime += Dt;
            switch (phase)
            {
                case Phase.Ready: MoveCamera(); time = end; return;
                case Phase.Playing: Play(); break;
                case Phase.Dying: if (phaseTime >= T.respawnTime) AfterDeath(); break;
                case Phase.Dropping: if (phaseTime >= T.dropTime) NewRun(); break;
            }
            time = end;
        }

        void Play()
        {
            stateTime += Dt;
            if (practice) { Practice(); return; }
            runTime += Dt; sectionTime += Dt;
            Hazards();
            if (phase != Phase.Playing) return;
            MoveHero();
            if (y > highest) highest = y;
            MoveCamera();

            // crossing a line wins over dying in the same step
            float middle = y + BodyH / 2;
            if (middle >= level.lineY[stage + 1]) { Cross(); return; }

            if (HitByFire()) { Die(Cause.Fire); return; }
            if (y + BodyH / 2 < DeathLine) { Die(Cause.Fall); return; }

            clock -= Dt;
            int shown = (int)Math.Ceiling(clock);
            if (shown != lastTick)
            {
                if (shown <= 4 && shown >= 1 && shown < lastTick) Say(Ev.Tick, x, y, shown);
                lastTick = shown;
            }
            if (clock <= 0) { clock = 0; Die(Cause.Clock); }
        }

        /// The practice room of the main menu: one screen that does not move, with everything that can kill. The line gives ten seconds and a heart every time he gets over it.
        void Practice()
        {
            Hazards(); StepRain();
            if (phase != Phase.Playing) return;
            MoveHero(); if (vy > 0 && y + BodyH > PracticeTop) vy = 0; MoveCamera();
            float middle = y + BodyH / 2;
            if (!overLine && middle >= PracticeLine) { overLine = true; clock = Math.Min(clock + T.lineSeconds, 60); lastTick = (int)Math.Ceiling(clock); if (hearts < T.hearts + 9) hearts += T.lineHearts; Say(Ev.LineCrossed, x, PracticeLine, 5); }
            else if (middle < PracticeLine - 12) overLine = false;
            if (HitByFire()) { Die(Cause.Fire); return; }
            clock -= Dt; int shown = (int)Math.Ceiling(clock);
            if (shown != lastTick) { if (shown <= 4 && shown >= 1 && shown < lastTick) Say(Ev.Tick, x, y, shown); lastTick = shown; }
            if (clock <= 0) { clock = 0; Die(Cause.Clock); }
        }

        void Cross()
        {
            if (stage == level.stages) { phase = Phase.Won; phaseTime = 0; for (int i = 0; i < fires.Length; i++) fires[i].alive = false; highest = level.TotalHeight; Say(Ev.LineCrossed, x, level.GoalY, 4); Say(Ev.Win, x, y, runTime); return; }
            int before = section;
            stage++; section = level.zone[stage];
            hearts += T.lineHearts;
            clock += T.lineSeconds; lastTick = (int)Math.Ceiling(clock);
            sectionTime = 0; respawnBox = -1;
            ResetRain();
            Say(Ev.LineCrossed, x, level.lineY[stage], section == before ? 0 : section);      // value: the new zone, 0 = same pen, 4 = won
        }

        // ---- the body --------------------------------------------------------------------
        void MoveHero()
        {
            switch (hero)
            {
                case Hero.Standing: Stand(); break;
                case Hero.Attached: Slide(); break;
                case Hero.PullingUp:
                    float k = Math.Min(1f, stateTime / T.pullUp);
                    y = pullFromY + (pullToY - pullFromY) * Math.Min(1f, k * 1.35f);
                    x = pullFromX + (pullToX - pullFromX) * Math.Max(0f, (k - 0.35f) / 0.65f);
                    if (k >= 1f) { x = pullToX; y = pullToY; hero = Hero.Standing; stateTime = 0; vx = 0; NoteRespawn(); }
                    break;
                default: Fly(); break;
            }
        }

        void Stand()
        {
            if (!SurfaceBox(surface, out Box b)) { Fall(); return; }
            y = b.y1;
            if (vx != 0)
            {
                float slow = 300f / Math.Max(0.02f, T.stopTime) * Dt;
                x += vx * Dt * 0.5f;
                vx = Math.Abs(vx) <= slow ? 0 : vx - Math.Sign(vx) * slow;
                float lo = Math.Max(Level.Inner0 + HalfW, b.x0 - 1f), hi = Math.Min(Level.Inner1 - HalfW, b.x1 + 1f);
                x = Math.Max(lo, Math.Min(hi, x));
            }
            if (surface >= RockBase && Ground(x, y, -T.rockSpeed * Dt - 0.1f, out int box, out float top, surface)) Land(box, top, 0);
        }

        void Slide()
        {
            if (!SurfaceBox(surface, out Box b)) { Fall(); return; }
            x = wallSide < 0 ? b.x1 + HalfW : b.x0 - HalfW;
            float t = Math.Max(0, Math.Min(1, (stateTime - T.slideHold) / Math.Max(0.01f, T.slideFull - T.slideHold)));
            float speed = T.slideSlow + (T.slideFast - T.slideSlow) * t;
            if (surface >= RockBase) speed = T.rockSpeed + T.slideSlow * 0.5f;
            else if (b.kind == Kind.Wall) speed = T.wallSlide;
            float dy = -speed * Dt;
            if (Ground(x, y, dy, out int box, out float top, surface)) { Land(box, top, 0); return; }
            y += dy; vy = -speed;
            if (y + BodyH * 0.75f < b.y0)
            {
                // the next piece of the same outer wall goes on under this one
                if (b.kind == Kind.Wall)
                    for (int i = 0; i < level.boxes.Length; i++)
                        if (level.boxes[i].kind == Kind.Wall && level.boxes[i].x0 == b.x0 && Math.Abs(level.boxes[i].y1 - b.y0) < 0.1f)
                        {
                            state[i].timer = Math.Max(state[i].timer, state[surface].timer);
                            surface = i; return;
                        }
                Say(Ev.SlideOff, x, y);
                Fall();
            }
        }

        void Fall() { Leave(); aiming = false; hero = Hero.Flying; stateTime = 0; if (vy > 0) vy = 0; }

        void Fly()
        {
            double t0 = time;
            float dx = vx * Dt, dy = vy * Dt - 0.5f * T.gravity * Dt * Dt;
            vy = Math.Max(-T.fastestFall, vy - T.gravity * Dt);
            if (dy < -T.fastestFall * Dt) dy = -T.fastestFall * Dt;

            // sideways
            if (dx != 0 && Side(x, y, dx, out int hit, out float wallX))
            {
                int side = dx > 0 ? 1 : -1;
                float stopX = wallX - side * HalfW;
                float part = Math.Max(0, Math.Min(1, (stopX - x) / dx));
                x = stopX;
                y += dy * part;
                Touch(hit, side, t0 + Dt * part);
                if (hero != Hero.Flying && hero != Hero.Slipping) return;
                dy *= 1 - part;
            }
            else x += dx;

            // up and down
            if (dy > 0 && Ceiling(x, y, dy, out float under)) { y = under - BodyH; vy = 0; Say(Ev.Bonk, x, under); }
            else if (dy <= 0 && Ground(x, y, dy, out int floor, out float top, -1)) { Land(floor, top, vy); return; }
            else y += dy;

            // pressed, but nothing was there
            if (pressWaiting && time + Dt - pressTime > T.catchEarly)
            {
                pressWaiting = false;
                lockoutUntil = pressTime + T.catchEarly + T.lockout;
                hero = Hero.Slipping; stateTime = 0;
                Say(Ev.Whiff, x, y + BodyH);
            }
            if (touchOpen && time + Dt - touchTime > T.catchLate)
            {
                touchOpen = false;
                if (hero != Hero.Slipping) { hero = Hero.Slipping; stateTime = 0; Say(Ev.Slip, touchX, touchY + BodyH); }
            }
            if (hero == Hero.Slipping && time > lockoutUntil && stateTime > 0.25f) { hero = Hero.Flying; }
        }

        void Touch(int box, int side, double at)
        {
            if (pressWaiting && at - pressTime <= T.catchEarly)
            {
                Grab(box, side, x, y, Math.Abs(at - pressTime) <= T.catchPerfect);
                return;
            }
            if (Math.Abs(vx) > 20f) Say(Ev.Bounce, x + side * HalfW, y + BodyH, 0, box);
            vx = -vx * T.bounce;
            if (time >= lockoutUntil) { touchOpen = true; touchTime = at; touchX = x; touchY = y; touchBox = box; touchSide = side; }
        }

        void Grab(int box, int side, float atX, float atY, bool perfect)
        {
            if (!SurfaceBox(box, out Box b)) return;
            pressWaiting = false; touchOpen = false; lockoutUntil = -1;
            surface = box; wallSide = side; facing = side; stateTime = 0; vx = vy = 0;
            perfectReady = perfect;
            x = side > 0 ? b.x0 - HalfW : b.x1 + HalfW;
            y = Math.Max(atY, b.y0 - BodyH + 3f);
            Say(perfect ? Ev.PerfectCatch : Ev.Catch, x + side * HalfW, y + BodyH, 0, box);
            float standX = side > 0 ? Math.Min(b.x0 + 4f, b.CX) : Math.Max(b.x1 - 4f, b.CX);
            bool edge = b.kind != Kind.Wall && y + BodyH >= b.y1 - T.edgeReach && box < RockBase && Free(standX, b.y1, box);
            if (box >= RockBase) edge = y + BodyH >= b.y1 - T.edgeReach;
            if (edge)
            {
                hero = Hero.PullingUp; pullFromX = x; pullFromY = y; pullToX = standX; pullToY = b.y1;
                Say(Ev.EdgeCatch, side > 0 ? b.x0 : b.x1, b.y1, 0, box);
                if (box >= RockBase) { x = standX; y = b.y1; hero = Hero.Standing; }
            }
            else hero = Hero.Attached;
            Arrive(box);
            if (held) aiming = true;
        }

        void Land(int box, float top, float speed)
        {
            bool same = surface == box;
            surface = box; y = top; vy = 0; hero = Hero.Standing; stateTime = 0;
            pressWaiting = false; touchOpen = false; lockoutUntil = -1; perfectReady = false;
            if (!same) Say(Ev.Land, x, y, -speed / T.fastestFall, box);
            Arrive(box);
            NoteRespawn();
            if (held && !aiming) { aiming = true; anchorX = fingerX; anchorY = fingerY; }
        }

        void NoteRespawn()
        {
            if (surface < 0 || surface >= RockBase) return;
            Box b = level.boxes[surface];
            if (b.kind == Kind.Bomb || b.kind == Kind.Wall || b.y1 < level.lineY[stage] - 0.1f) return;
            if (respawnBox < 0 || b.y1 > level.boxes[respawnBox].y1) respawnBox = surface;
        }

        // ---- box checks ------------------------------------------------------------------
        /// The box of a surface number. False if it is not there now (exploded bomb, broken rock).
        public bool SurfaceBox(int i, out Box b)
        {
            b = default;
            if (i < 0) return false;
            if (i >= RockBase)
            {
                Rock r = rocks[i - RockBase];
                if (!r.alive) return false;
                b = new Box { x0 = r.x - RockW / 2, x1 = r.x + RockW / 2, y1 = r.y, y0 = r.y - RockH, kind = Kind.Rock, section = 3 };
                return true;
            }
            b = level.boxes[i];
            return state[i].gone <= 0;
        }
        bool Usable(int i) => SurfaceBox(i, out _);

        bool Side(float px, float py, float dx, out int hit, out float wallX)
        {
            hit = -1; wallX = 0; float best = float.MaxValue;
            float front = px + Math.Sign(dx) * HalfW, y0 = py + 0.5f, y1 = py + BodyH - 0.5f;
            Box[] all = level.boxes;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].y1 <= y0 || all[i].y0 >= y1 || state[i].gone > 0) continue;
                SideOne(i, all[i].x0, all[i].x1, front, dx, ref hit, ref wallX, ref best);
            }
            for (int i = 0; i < rocks.Length; i++)
                if (rocks[i].alive && rocks[i].y > y0 + 2f && rocks[i].y - RockH < y1)
                    SideOne(RockBase + i, rocks[i].x - RockW / 2, rocks[i].x + RockW / 2, front, dx, ref hit, ref wallX, ref best);
            return hit >= 0;
        }

        static void SideOne(int i, float x0, float x1, float front, float dx, ref int hit, ref float wallX, ref float best)
        {
            float face = dx > 0 ? x0 : x1, gap = dx > 0 ? face - front : front - face;
            if (gap < -1.6f || gap > Math.Abs(dx) || gap >= best) return;
            best = gap; hit = i; wallX = face;
        }

        bool Ceiling(float px, float py, float dy, out float under)
        {
            under = float.MaxValue; float head = py + BodyH;
            Box[] all = level.boxes;
            for (int i = 0; i < all.Length; i++)
            {
                if (state[i].gone > 0 || px + HalfW <= all[i].x0 + 0.01f || px - HalfW >= all[i].x1 - 0.01f) continue;
                if (head <= all[i].y0 + 0.01f && head + dy > all[i].y0 && all[i].y0 < under) under = all[i].y0;
            }
            return under < float.MaxValue;
        }

        bool Ground(float px, float py, float dy, out int hit, out float top, int except)
        {
            hit = -1; top = float.MinValue;
            Box[] all = level.boxes;
            for (int i = 0; i < all.Length; i++)
            {
                if (i == except || state[i].gone > 0 || px + HalfW <= all[i].x0 + 0.01f || px - HalfW >= all[i].x1 - 0.01f) continue;
                if (py >= all[i].y1 - 0.01f && py + dy <= all[i].y1 && all[i].y1 > top) { top = all[i].y1; hit = i; }
            }
            for (int i = 0; i < rocks.Length; i++)
            {
                if (!rocks[i].alive || RockBase + i == except || Math.Abs(px - rocks[i].x) >= HalfW + RockW / 2) continue;
                if (vy > 0 || py < rocks[i].y - 2f || py + dy > rocks[i].y || rocks[i].y <= top) continue;
                top = rocks[i].y; hit = RockBase + i;
            }
            return hit >= 0;
        }

        /// Is there room to stand here?
        bool Free(float px, float py, int except)
        {
            Box[] all = level.boxes;
            for (int i = 0; i < all.Length; i++)
                if (i != except && state[i].gone <= 0 && px + HalfW > all[i].x0 + 0.1f && px - HalfW < all[i].x1 - 0.1f && py + BodyH > all[i].y0 + 0.1f && py < all[i].y1 - 0.1f)
                    return false;
            return true;
        }

        /// True when a press right now would hold on to something. Used for the open hands.
        public bool CatchPossible()
        {
            if (phase != Phase.Playing || (hero != Hero.Flying && hero != Hero.Slipping) || time < lockoutUntil) return false;
            if (touchOpen && time - touchTime <= T.catchLate) return true;
            float px = x, py = y, v = vy;
            int steps = (int)(T.catchEarly / Dt);
            for (int i = 0; i < steps; i++)
            {
                if (Side(px, py, vx * Dt, out _, out _)) return true;
                px += vx * Dt; float dy = v * Dt; v = Math.Max(-T.fastestFall, v - T.gravity * Dt);
                if (dy < 0 && Ground(px, py, dy, out _, out _, -1)) return false;
                py += dy;
            }
            return false;
        }

        // ---- camera ----------------------------------------------------------------------
        void MoveCamera()
        {
            if (practice) { camY = camHigh = StartCam; return; }
            float want = y + BodyH / 2 - ScreenH * T.cameraHeight;
            if (phase == Phase.Ready && deaths == 0 && highest <= 0) want = Math.Min(want, StartCam);
            // the picture follows him up, and also down when he falls (fallRoom far), so the player sees him cross the red line
            want = Math.Max(want, Math.Max(camHigh - T.fallRoom - T.deadRoom, StartCam));
            float quick = want > camY ? T.cameraFollow : T.cameraFollow * 1.5f;
            camY += (want - camY) * (1 - (float)Math.Exp(-quick * Dt));
            if (camY > camHigh) camHigh = camY;
        }
        public const float StartCam = -96f;
        /// The dead line. When his middle is under it he is cut in two. It lies deadRoom under the lower edge of what could be seen from the highest place he reached, so a fall onto a ledge just below the picture can still be saved. The game draws it as a thin red line when he falls towards it.
        public float DeathLine => camHigh - T.deadRoom;
    }
}
