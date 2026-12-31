using System;

namespace Slap
{
    public partial class World
    {
        // ---- the finger ------------------------------------------------------------------
        /// "at" says when the step handles it, "stamp" is the exact moment the finger came down.
        public void Press(double at, float px, float py) => Press(at, px, py, at);
        public void Press(double at, float px, float py, double stamp) => queue.Add(new Input { time = at, type = 0, x = px, y = py, stamp = stamp });
        public void Move(double at, float px, float py) => queue.Add(new Input { time = at, type = 1, x = px, y = py });
        public void Release(double at, float px, float py) => queue.Add(new Input { time = at, type = 2, x = px, y = py });

        /// Forget the finger (pause menu, hidden tab, cards).
        public void DropFinger() { queue.Clear(); held = aiming = false; pressWaiting = false; }

        void Handle(Input i)
        {
            fingerX = i.x; fingerY = i.y;
            if (i.type == 0) OnPress(i.stamp);
            else if (i.type == 2) OnRelease();
        }

        void OnPress(double at)
        {
            held = true; anchorX = fingerX; anchorY = fingerY;
            if (phase == Phase.Ready) { phase = Phase.Playing; phaseTime = 0; Say(Ev.StartPress, x, y); }
            if (phase == Phase.Dropping && phaseTime > 0.25f) { NewRun(); held = false; return; }
            if (phase == Phase.Won && phaseTime > 1f) { NewRun(); held = false; return; }
            if (phase != Phase.Playing) return;
            if (hero == Hero.Standing || hero == Hero.Attached || hero == Hero.PullingUp) { aiming = true; return; }
            if (at < lockoutUntil) return;                             // still flailing: this press does nothing
            if (touchOpen && at - touchTime <= T.catchLate && Usable(touchBox))
            {
                Grab(touchBox, touchSide, touchX, touchY, Math.Abs(at - touchTime) <= T.catchPerfect);
                return;
            }
            pressWaiting = true; pressTime = at;
        }

        void OnRelease()
        {
            bool go = Aim(out float dx, out float dy, out float speed, out _);
            held = aiming = false;
            if (go && phase == Phase.Playing) ThrowHim(dx, dy, speed);
        }

        /// Direction and speed of the throw he would make right now. False = finger has not moved far enough.
        public bool Aim(out float dx, out float dy, out float speed, out float power)
        {
            dx = 0; dy = 1; speed = 0; power = 0;
            if (!aiming) return false;
            float ax = anchorX - fingerX, ay = anchorY - fingerY;
            if (T.dragToward) { ax = -ax; ay = -ay; }
            float len = (float)Math.Sqrt(ax * ax + ay * ay);
            if (len < T.dragNone) return false;
            power = Math.Min(1f, (len - T.dragNone) / Math.Max(1f, T.dragFull - T.dragNone));
            float angle = (float)(Math.Atan2(ay, ax) * 180 / Math.PI);
            if (angle < -90) angle += 360;                             // straight down counts to the side it leans to
            angle = ClampAngle(angle);
            dx = (float)Math.Cos(angle * Math.PI / 180); dy = (float)Math.Sin(angle * Math.PI / 180);
            speed = T.throwWeakest + (T.throwFull - T.throwWeakest) * power;
            if (perfectReady) speed *= T.perfectBonus;
            if (OnOuterWall) speed *= T.wallThrow;
            if (BlastReady) speed = T.blastThrow;
            return true;
        }

        public float ClampAngle(float angle)
        {
            float lo = T.angleMin, hi = 180 - T.angleMin;
            if (hero == Hero.Attached) { if (wallSide < 0) hi = 90 - T.wallAngle; else lo = 90 + T.wallAngle; }
            return Math.Max(lo, Math.Min(hi, angle));
        }

        /// He holds one of the two slippery outer walls of the shaft.
        public bool OnOuterWall => hero == Hero.Attached && surface >= 0 && surface < RockBase && level.boxes[surface].kind == Kind.Wall;

        /// True in the last moment of a fuse, when leaving the bomb means flying with the explosion.
        public bool BlastReady
        {
            get
            {
                if (surface < 0 || surface >= RockBase || level.boxes[surface].kind != Kind.Bomb) return false;
                float f = state[surface].fuse;
                return f > 0 && f <= T.blastWindow;
            }
        }

        void ThrowHim(float dx, float dy, float speed)
        {
            if (hero == Hero.PullingUp) { x = pullToX; y = pullToY; }
            bool blast = BlastReady;
            int from = surface;
            vx = dx * speed; vy = dy * speed;
            if (Math.Abs(vx) > 1) facing = vx > 0 ? 1 : -1;
            float strength = (speed - T.throwWeakest) / Math.Max(1f, T.throwFull - T.throwWeakest);
            Leave();
            hero = Hero.Flying; stateTime = 0;
            calmBox = -1;
            Say(blast ? Ev.BlastThrow : Ev.Throw, x, y, strength, from);
            if (blast) Explode(from);
        }

        void Leave() { surface = -1; perfectReady = false; touchOpen = false; pressWaiting = false; lockoutUntil = -1; }
    }
}
