using System;

namespace Slap
{
    public partial class World
    {
        // ---- runs, lives, dying ----------------------------------------------------------
        public void NewRun()
        {
            phase = Phase.Ready; phaseTime = 0; stage = 1; section = level.zone[1]; hearts = T.hearts; clock = T.startSeconds;
            runTime = 0; highest = 0; deaths = 0; cause = Cause.None; lastHeart = false; respawnBox = -1;
            practice = false;
            PlaceAt(level.startBox[1]);
            camY = camHigh = StartCam;
            ResetHazards();
            Say(Ev.NewRun, x, y);
        }

        /// The main menu: the same floor and the first two ledges, to try a throw and a catch. No clock, no hearts, no death.
        public void BeginPractice()
        {
            NewRun(); practice = true; overLine = false; fireIn = PracticeFire;
            ResetHazards();
        }

        void PlaceAt(int box)
        {
            Box b = level.boxes[box];
            Leave(); aiming = held = false;
            x = b.CX; y = b.y1; vx = vy = 0; hero = Hero.Standing; stateTime = 0; surface = box; calmBox = box;
            lastTick = (int)Math.Ceiling(clock);
        }

        /// For tests, the bot and the capture tool: begin at the start of a section.
        public void StartAt(int s)
        {
            NewRun();
            stage = s; section = level.zone[s]; highest = level.lineY[s];
            PlaceAt(level.startBox[s]);
            camY = camHigh = s == 1 ? StartCam : y + BodyH / 2 - ScreenH * T.cameraHeight;
        }

        public void Die(Cause why)
        {
            if (phase != Phase.Playing) return;
            cause = why; deaths++; hearts--; lastHeart = hearts <= 0;
            phase = Phase.Dying; phaseTime = 0; hero = Hero.Dead; aiming = false;
            Say(Ev.Died, x, y, (int)why, surface);
            Say(Ev.HeartLost, x, y, hearts);
        }

        /// Where the camera will be when he comes back (the picture glides there during the death).
        public float RespawnCam()
        {
            int box = RespawnBox();
            return stage == 1 && box == level.startBox[1] ? StartCam : level.boxes[box].y1 + BodyH / 2 - ScreenH * T.cameraHeight;
        }
        int RespawnBox() => cause == Cause.Clock || respawnBox < 0 ? level.startBox[stage] : respawnBox;

        void AfterDeath()
        {
            // practice: he always comes back on the floor, with ten seconds. After the last heart the hearts are simply full again
            if (practice) { if (lastHeart) { hearts = T.hearts; lastHeart = false; } clock = T.startSeconds; camY = camHigh = StartCam; overLine = false; fireIn = PracticeFire; PlaceAt(level.startBox[1]); phase = Phase.Ready; phaseTime = 0; ResetHazards(); Say(Ev.Respawn, x, y); return; }
            if (lastHeart) { phase = Phase.Dropping; phaseTime = 0; Say(Ev.DropStart, x, y, highest / level.TotalHeight); return; }
            bool byClock = cause == Cause.Clock;
            int box = RespawnBox();
            // back on the line of the stage: at least 10 seconds, like a fresh start. Back on a ledge further up: at least 5. More than that is kept
            bool onLine = box == level.startBox[stage];
            clock = byClock ? T.startSeconds : Math.Max(clock, onLine ? T.startSeconds : T.respawnMinSeconds);
            camY = camHigh = RespawnCam();
            if (byClock) respawnBox = -1;
            PlaceAt(box);
            phase = Phase.Ready; phaseTime = 0;
            ResetHazards();
            Say(Ev.Respawn, x, y);
        }

        void ResetHazards()
        {
            for (int i = 0; i < state.Length; i++) { state[i] = default; if (Hidden(i)) state[i].gone = 1e9f; }
            ResetRain();
        }

        /// In a run the blocks of the practice room are not there. In the practice room only they and the floor are
        bool Hidden(int i) { Box b = level.boxes[i]; if (b.kind == Kind.Wall) return false; return practice ? !b.practice && i != level.startBox[1] : b.practice; }

        void ResetRain()
        {
            rainTime = 0; rainNext = 0;
            for (int i = 0; i < rocks.Length; i++) rocks[i] = default;
            for (int i = 0; i < fires.Length; i++) fires[i] = default;
        }

        // ---- everything that wants to kill him -------------------------------------------
        void Arrive(int box)
        {
            if (box >= RockBase)
            {
                ref Rock r = ref rocks[box - RockBase];
                if (r.crumble <= 0) { r.crumble = T.rockCrumble; Say(Ev.RockGrab, r.x, r.y, 0, box); }
                return;
            }
            if (level.boxes[box].kind == Kind.Bomb && state[box].fuse <= 0)
            {
                state[box].fuse = T.fuse; state[box].beeps = 0;
                Say(Ev.FuseLit, level.boxes[box].CX, level.boxes[box].y1, 0, box);
            }
        }

        bool HasSpikes(int i) => level.boxes[i].section == 1 && (level.boxes[i].kind == Kind.Block || level.boxes[i].kind == Kind.Wall);

        void Hazards()
        {
            Box[] all = level.boxes;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].kind == Kind.Bomb) StepBomb(i);
                else if (section == 1 && HasSpikes(i)) StepSpike(i);
                if (phase != Phase.Playing) return;
            }
            if (section == 3 && !practice) StepRain();
        }

        void StepSpike(int i)
        {
            ref BoxState s = ref state[i];
            if (s.spike > 0)
            {
                s.spike -= Dt;
                if (surface == i) { Die(Cause.Spike); return; }
                if (s.spike <= 0) Say(Ev.SpikeIn, level.boxes[i].CX, level.boxes[i].y1, 0, i);
                return;
            }
            if (surface == i && i != calmBox)
            {
                float before = s.timer;
                s.timer += Dt;
                if (before < T.spikeWarn && s.timer >= T.spikeWarn) Say(Ev.SpikeWarn, x, y, 0, i);
                if (s.timer >= T.spikeTime)
                {
                    s.timer = 0; s.spike = T.spikeOut;
                    s.spikeFace = (sbyte)(hero == Hero.Attached ? -wallSide : 0);
                    Say(Ev.SpikeOut, x, y, s.spikeFace, i);
                    Die(Cause.Spike);
                }
            }
            else if (s.timer > 0) s.timer = Math.Max(0, s.timer - Dt);
        }

        void StepBomb(int i)
        {
            ref BoxState s = ref state[i];
            Box b = level.boxes[i];
            if (s.gone > 0)
            {
                s.gone -= Dt;
                if (s.gone <= 0)
                {
                    bool inside = x + HalfW > b.x0 - 1 && x - HalfW < b.x1 + 1 && y + BodyH > b.y0 - 1 && y < b.y1 + 1;
                    if (inside) s.gone = Dt; else Say(Ev.BombBack, b.CX, (b.y0 + b.y1) / 2, 0, i);
                }
                return;
            }
            if (s.fuse <= 0) return;
            float before = s.fuse;
            s.fuse -= Dt;
            // three beeps, each closer to the next; the last one marks the start of the blast window
            for (int k = 0; k < 3; k++)
                if (before > BeepAt(k) && s.fuse <= BeepAt(k)) { s.beeps = (byte)(k + 1); Say(Ev.BombBeep, b.CX, b.y1, k + 1, i); }
            if (s.fuse > 0) return;
            bool on = surface == i;
            Explode(i);
            if (on) Die(Cause.Bomb);
        }

        float BeepAt(int k) => k == 0 ? T.fuse * 0.98f : k == 1 ? T.fuse * 0.55f : T.blastWindow;

        void Explode(int i)
        {
            Box b = level.boxes[i];
            state[i] = default; state[i].gone = T.bombBack;
            Say(Ev.BombBoom, b.CX, (b.y0 + b.y1) / 2, 0, i);
        }

        void StepRain()
        {
            rainTime += Dt;
            Drop[] d = level.drops;
            float top = camY + ScreenH;
            if (practice)
            {
                // practice: one flame now and then, never a rock. It falls where he is, so it must be seen and left
                fireIn -= Dt;
                if (fireIn > T.fireWarn && fireIn - Dt <= T.fireWarn) fireX = Math.Max(Level.Inner0 + 6, Math.Min(Level.Inner1 - 6, x));
                if (fireIn <= 0) { AddFire(fireX, top + 2); fireIn = PracticeFire; }
            }
            else if (d.Length > 0)
            {
                int round = rainNext / d.Length;
                Drop n = d[rainNext % d.Length];
                float at = n.time + round * level.dropLoop;
                if (rainTime >= at)
                {
                    if (n.rock) AddRock(n.x, top + RockH); else AddFire(n.x, top + 2);
                    rainNext++;
                }
            }
            for (int i = 0; i < fires.Length; i++)
            {
                if (!fires[i].alive) continue;
                float ny = fires[i].y - T.fireSpeed * Dt;
                for (int k = 0; k < level.boxes.Length; k++)
                {
                    Box b = level.boxes[k];
                    if (fires[i].x + FireW / 2 <= b.x0 || fires[i].x - FireW / 2 >= b.x1 || fires[i].y < b.y1 - 0.01f || ny > b.y1) continue;
                    fires[i].alive = false; Say(Ev.FireHit, fires[i].x, b.y1, 0, k); break;
                }
                fires[i].y = ny;
                if (ny < camY - 40) fires[i].alive = false;
            }
            for (int i = 0; i < rocks.Length; i++)
            {
                if (!rocks[i].alive) continue;
                bool gone = false;
                if (rocks[i].crumble > 0) { rocks[i].crumble -= Dt; gone = rocks[i].crumble <= 0; }
                float under = rocks[i].y - RockH, ny = under - T.rockSpeed * Dt;
                for (int k = 0; k < level.boxes.Length && !gone; k++)
                {
                    Box b = level.boxes[k];
                    if (rocks[i].x + RockW / 2 <= b.x0 || rocks[i].x - RockW / 2 >= b.x1 || under < b.y1 - 0.01f || ny > b.y1) continue;
                    gone = true;
                }
                if (gone) { rocks[i].alive = false; Say(Ev.RockBreak, rocks[i].x, rocks[i].y - RockH / 2, 0, RockBase + i); continue; }
                rocks[i].y -= T.rockSpeed * Dt;
                if (rocks[i].y < camY - 40) rocks[i].alive = false;
            }
        }

        void AddRock(float rx, float ry)
        {
            for (int i = 0; i < rocks.Length; i++)
                if (!rocks[i].alive) { rocks[i] = new Rock { alive = true, x = rx, y = ry }; Say(Ev.RockFall, rx, ry, 0, RockBase + i); return; }
        }

        void AddFire(float fx, float fy)
        {
            for (int i = 0; i < fires.Length; i++)
                if (!fires[i].alive) { fires[i] = new Fire { alive = true, x = fx, y = fy }; Say(Ev.FireFall, fx, fy); return; }
        }

        /// Blinking markers at the top edge: how long until fire falls in this column (0..fireWarn), or false.
        public bool Marker(int ahead, out float fx, out float left)
        {
            fx = left = 0;
            Drop[] d = level.drops;
            if (practice) { fx = fireX; left = fireIn; return phase == Phase.Playing && ahead == 0 && fireIn <= T.fireWarn; }
            if (section != 3 || phase != Phase.Playing || d.Length == 0) return false;
            int n = rainNext + ahead;
            Drop k = d[n % d.Length];
            left = k.time + n / d.Length * level.dropLoop - rainTime;
            fx = k.x;
            return !k.rock && left <= T.fireWarn;
        }

        bool HitByFire()
        {
            if (section != 3 && !practice) return false;
            for (int i = 0; i < fires.Length; i++)
                if (fires[i].alive && Math.Abs(fires[i].x - x) < HalfW - 1 + FireW / 2 && fires[i].y < y + BodyH - 2 && fires[i].y + FireH > y + 1) return true;
            return false;
        }
    }
}
