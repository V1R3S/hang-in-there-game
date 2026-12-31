using System;

namespace Slap
{
    /// Every number that decides how the game feels. Distances in u (screen = 180 x 320 u), times in seconds.
    [Serializable]
    public class TuningData
    {
        // flying
        public float gravity = 900f;
        public float fastestFall = 260f;
        public float throwWeakest = 130f;
        public float throwFull = 400f;
        public float perfectBonus = 1.15f;
        public float blastThrow = 560f;
        // aiming
        public float dragNone = 6f;
        public float dragFull = 40f;
        public float angleMin = 15f;
        public float wallAngle = 10f;
        public bool dragToward = false;          // false = pull back like a slingshot
        // catching
        public float catchEarly = 0.3f;
        public float catchLate = 0.26f;
        public float catchPerfect = 0.05f;
        public float lockout = 0.12f;
        public float bounce = 0.35f;
        public float edgeReach = 12f;
        public float pullUp = 0.12f;
        public float stopTime = 0.1f;
        // sliding on a wall
        public float slideSlow = 10f;
        public float slideFast = 40f;
        public float slideHold = 0.5f;
        public float slideFull = 1.5f;
        public float wallSlide = 110f;            // the two outer walls are slippery: he slides this fast at once, so a wall can save him but cannot be climbed
        public float wallThrow = 0.6f;            // and a throw from an outer wall has only this much of its speed
        // clock and lives
        public float startSeconds = 10f;
        public float lineSeconds = 10f;
        public float respawnMinSeconds = 5f;        // he comes back on a ledge inside the stage with at least this. On the line itself he gets at least startSeconds (Khaled, 30 December)
        public int hearts = 10;
        public int lineHearts = 1;                // every line he crosses gives this many hearts
        public float respawnTime = 0.75f;
        public float dropTime = 1.2f;
        // spikes
        public float spikeWarn = 1.6f;
        public float spikeTime = 2.5f;
        public float spikeOut = 0.4f;
        // bombs
        public float fuse = 2f;
        public float blastWindow = 0.5f;
        public float bombBack = 1.5f;
        // falling things
        public float fireWarn = 0.9f;
        public float fireSpeed = 90f;
        public float rockSpeed = 40f;
        public float rockCrumble = 1.5f;
        // camera
        public float cameraFollow = 7f;
        public float cameraHeight = 0.36f;
        public float fallRoom = 96f;              // how far the picture follows him down when he falls. He is lost at the red line (the old lower edge), the picture only goes on so you see it

        public float deadRoom = 80f;               // the dead line lies this far under the lower edge of the picture (0 = on the edge, as before 31 December)

        public TuningData Copy() => (TuningData)MemberwiseClone();
    }
}
