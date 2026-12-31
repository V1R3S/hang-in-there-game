using System;
using System.Collections.Generic;

namespace Slap
{
    public enum Hero : byte { Standing, Attached, PullingUp, Flying, Slipping, Dead }
    public enum Phase : byte { Ready, Playing, Dying, Dropping, Won }
    public enum Cause : byte { None, Spike, Bomb, Fire, Fall, Clock }

    public enum Ev : byte
    {
        Throw, BlastThrow, Land, Catch, PerfectCatch, EdgeCatch, Bounce, Slip, Whiff, Bonk, SlideOff, StartPress,
        SpikeWarn, SpikeOut, SpikeIn, FuseLit, BombBeep, BombBoom, BombBack,
        FireWarn, FireFall, FireHit, RockFall, RockGrab, RockBreak,
        LineCrossed, Tick, Died, HeartLost, Respawn, DropStart, NewRun, Win
    }

    public struct Event { public Ev type; public float x, y, value; public int box; }

    public struct BoxState
    {
        public float timer;                       // spikes: how long he has been here
        public float spike;                       // > 0 while the spikes are out
        public sbyte spikeFace;                   // 0 top, -1 left side, 1 right side
        public float fuse;                        // > 0 while the bomb burns: time left
        public float gone;                        // > 0 while the bomb is away: time left
        public byte beeps;
    }

    public struct Rock { public bool alive; public float x, y; public float crumble; }     // x centre, y top
    public struct Fire { public bool alive; public float x, y; }                             // y lowest point

    public struct Input { public double time, stamp; public byte type; public float x, y; }        // type 0 press, 1 move, 2 release

    /// The whole game as numbers. No Unity in here, so tests and the bot can run it thousands of times faster than real time.
    public partial class World
    {
        public const float Dt = 1f / 120f;
        public const float BodyW = 6f, BodyH = 16f, HalfW = BodyW / 2;
        public const float ScreenW = 180f, ScreenH = 320f;
        public const float RockW = 16f, RockH = 10f, FireW = 6f, FireH = 12f;
        public const int RockBase = 10000;       // surface numbers from here on are rocks

        public delegate void InputTap(World w, int steps);
        public readonly Level level;
        public TuningData T;

        // hero. x = middle, y = feet
        public float x, y, vx, vy;
        public Hero hero;
        public int surface = -1;
        public int wallSide;                     // -1: the wall is on his left, 1: on his right
        public int facing = 1;
        public float stateTime;
        public bool perfectReady;
        public float pullFromX, pullFromY, pullToX, pullToY;

        // finger
        public bool held, aiming;
        public float anchorX, anchorY, fingerX, fingerY;
        bool pressWaiting; double pressTime;
        double lockoutUntil = -1;
        bool touchOpen; double touchTime; float touchX, touchY; int touchBox, touchSide;

        // run
        public Phase phase = Phase.Ready;
        public double time;                      // counts only while playing
        public float phaseTime;
        public float clock, runTime;
        public int hearts, deaths;
        public int stage = 1;                    // which stretch he is in, 1..level.stages
        public int section = 1;                  // the zone of that stretch: 1 spikes, 2 bombs, 3 fire
        public float highest, sectionTime;
        public Cause cause;
        public bool lastHeart;
        public int respawnBox = -1;
        int calmBox = -1;
        public float camY;                       // bottom of the screen
        public float camHigh;                    // the highest place the bottom of the screen has been in this life
        public bool practice;                    // the main menu: he can throw and catch, nothing counts and nothing kills
        public const float PracticeY = 0f;       // drawings above this belong to the run and are hidden in the menu (the practice room has its own blocks)
        public const float PracticeTop = 222f;   // he cannot fly out of the top of the picture
        public const float PracticeLine = 136f;  // the line of the practice room
        public const float PracticeFire = 9f;    // seconds between two flames in the practice room
        bool overLine; float fireIn, fireX;
        int lastTick = 99;

        public BoxState[] state;
        public Rock[] rocks = new Rock[6];
        public Fire[] fires = new Fire[8];
        public float rainTime; int rainNext;
        public List<Event> events = new List<Event>(32);
        public bool quiet;                       // the bot does not need events
        List<Input> queue = new List<Input>(16);

        public World(Level level, TuningData tuning)
        {
            this.level = level; T = tuning;
            state = new BoxState[level.boxes.Length];
            NewRun();
        }

        /// A copy the bot can play forward without touching the real game.
        public World Clone()
        {
            var w = (World)MemberwiseClone();
            w.state = (BoxState[])state.Clone();
            w.rocks = (Rock[])rocks.Clone();
            w.fires = (Fire[])fires.Clone();
            w.events = new List<Event>(4);
            w.queue = new List<Input>(8);
            w.quiet = true;
            return w;
        }

        void Say(Ev e, float ex, float ey, float value = 0, int box = -1)
        {
            if (!quiet) events.Add(new Event { type = e, x = ex, y = ey, value = value, box = box });
        }
    }
}
