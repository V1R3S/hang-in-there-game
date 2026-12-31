using UnityEngine;

namespace Slap
{
    /// Where hands, feet and body should be. Units: screen pixels from the middle of his feet, looking right.
    public struct StickPose
    {
        public Vector2 hip, neck, head, h1, h2, f1, f2, look;      // h1, f1 = far hand and foot, h2, f2 = near ones. head = direction from the neck
        public float armBend1, armBend2, kneeBend1, kneeBend2;

        static Vector2 V(float x, float y) => new Vector2(x, y);
        static StickPose Base() => new StickPose { hip = V(0, 57), neck = V(0, 98), head = V(.05f, 1), h1 = V(-19, 54), h2 = V(20, 54), f1 = V(-11, 4), f2 = V(12, 4), look = V(.5f, .7f), armBend1 = -1, armBend2 = 1, kneeBend1 = -1, kneeBend2 = -1 };
        static float S(float t, float speed, float add = 0) => Mathf.Sin(t * speed * 6.2832f + add);

        public static StickPose Idle(float t)
        {
            StickPose p = Base(); float b = S(t, .55f) * 1.6f;
            p.hip.y += b * .5f + 1; p.neck.y += b + 1; p.kneeBend2 = 1; p.h1 += V(-1, b); p.h2 += V(1, b); p.look = V(.35f + S(t, .13f) * .5f, .8f); p.head = V(.12f * S(t, .21f), 1); return p;
        }
        public static StickPose Nervous(float t, float k)
        {
            StickPose p = Base(); float s = S(t, 7) * 2 * k; p.hip = V(s, 46); p.neck = V(-s, 88); p.h1 = V(-13 + s, 98 + S(t, 9) * 3); p.h2 = V(14 - s, 97 - S(t, 9) * 3); p.armBend1 = 1; p.armBend2 = -1;
            p.f1 = V(-7 + S(t, 6) * 3 * k, 2 + Mathf.Max(0, S(t, 5)) * 5 * k); p.f2 = V(7, 2 + Mathf.Max(0, -S(t, 5)) * 5 * k); p.look = V(0, -.9f); return p;
        }
        /// Leans back like a pulled spring. dir = where he will fly
        public static StickPose Aim(Vector2 dir, float power, float t)
        {
            StickPose p = Base(); float s = power >= 1 ? S(t, 14) * 1.3f : 0;
            p.hip = V(-dir.x * 13 * power + s, 52 - 6 - 19 * power); p.neck = p.hip + V(-dir.x * 24 * power + .01f, 40 - 7 * power); p.head = V(dir.x * .6f, 1);
            p.h1 = p.neck + V(-dir.x * 34 - 8, -20 - 22 * power); p.h2 = p.neck + V(-dir.x * 28 + 12, -24 - 18 * power); p.f1 = V(-12, 3); p.f2 = V(12, 3); p.look = dir; p.kneeBend1 = p.kneeBend2 = dir.x >= 0 ? 1 : -1; p.kneeBend1 = 1; p.kneeBend2 = 1; return p;
        }
        public static StickPose Rise(float t)
        {
            StickPose p = Base(); p.hip = V(-2, 54); p.neck = V(3, 97); p.h1 = V(-2, 146); p.h2 = V(18, 142); p.armBend1 = 1; p.armBend2 = -1; p.f1 = V(-14, 0 + S(t, 3) * 2); p.f2 = V(-2, 8); p.look = V(.5f, 1); return p;
        }
        public static StickPose Fall(float t)
        {
            StickPose p = Base(); p.hip = V(0, 52); p.neck = V(-3, 94); p.h1 = V(-34, 116 + S(t, 5) * 9); p.h2 = V(34, 114 - S(t, 5) * 9); p.armBend1 = 1; p.armBend2 = -1; p.f1 = V(-18, 8 + S(t, 4) * 5); p.f2 = V(17, 14 - S(t, 4) * 5); p.look = V(.3f, -1); return p;
        }
        public static StickPose Reach(float t)
        {
            StickPose p = Base(); p.hip = V(-5, 53); p.neck = V(3, 95); p.h1 = V(26, 132); p.h2 = V(42, 112); p.armBend1 = 1; p.armBend2 = -1; p.f1 = V(-22, 10); p.f2 = V(6, 6); p.look = V(1, .5f); return p;
        }
        /// The wall is on his right side, its face 20 px from his middle
        public static StickPose Hang(float t, float slide)
        {
            StickPose p = Base(); float b = S(t, .8f) * 1.5f; p.hip = V(-7, 50 + b); p.neck = V(-3, 91 + b); p.h1 = V(21, 119); p.h2 = V(-31, 76 + b * 2); p.armBend1 = 1; p.armBend2 = 1; p.f1 = V(19, 24 + S(t, 5) * 5 * slide); p.f2 = V(-6, -2 - b); p.kneeBend1 = 1; p.kneeBend2 = 1; p.look = V(-.4f, .8f); p.head = V(-.15f, 1); return p;
        }
        public static StickPose HangAim(Vector2 dir, float power, float t)
        {
            StickPose p = Hang(t, 0); float s = power >= 1 ? S(t, 14) * 1.3f : 0; p.hip = V(-3 + 6 * power + s, 47 - 9 * power); p.neck = V(-10 * power, 88 - 6 * power); p.f1 = V(19, 22); p.f2 = V(19, 6); p.h2 = p.neck + V(-26, -24); p.look = dir; return p;
        }
        /// hands on the hips, looking up at the big number (main menu)
        public static StickPose Proud(float t)
        {
            StickPose p = Base(); float b = S(t, .5f) * 1.2f; p.hip.y += b * .4f; p.neck.y += b; p.h1 = V(-9, 60 + b * .4f); p.h2 = V(9, 60 + b * .4f); p.armBend1 = -1; p.armBend2 = 1; p.f1 = V(-15, 4); p.f2 = V(15, 4); p.kneeBend1 = -1; p.kneeBend2 = 1; p.look = V(.15f, 1); p.head = V(.02f, 1); return p;
        }
        public static StickPose PullUp(float k)
        {
            StickPose p = Base(); p.hip = V(-4, 40 + 12 * k); p.neck = V(4, 82 + 12 * k); p.h1 = V(20, 104 - 60 * k); p.h2 = V(24, 100 - 60 * k); p.armBend1 = 1; p.armBend2 = 1; p.f1 = V(-8, -4); p.f2 = V(14 * k, 20 * k); p.look = V(.6f, 1); return p;
        }
        public static StickPose Slip(float t)
        {
            StickPose p = Base(); float a = t * 21; p.hip = V(0, 52); p.neck = V(-7, 93); p.h1 = p.neck + V(Mathf.Cos(a), Mathf.Sin(a)) * 46; p.h2 = p.neck + V(Mathf.Cos(a + 3.1f), Mathf.Sin(a + 3.1f)) * 46; p.f1 = p.hip + V(Mathf.Cos(-a) * 22, -44 + Mathf.Sin(-a) * 9); p.f2 = p.hip + V(Mathf.Cos(-a + 3.1f) * 22, -44 + Mathf.Sin(-a + 3.1f) * 9); p.look = V(0, -.6f); return p;
        }
        public static StickPose Land(float k)
        {
            StickPose p = Base(); p.hip = V(0, 52 - 20 * k); p.neck = V(3, 94 - 24 * k); p.h1 = V(-34, 58 - 10 * k); p.h2 = V(36, 58 - 10 * k); p.f1 = V(-14, 3); p.f2 = V(14, 3); p.kneeBend1 = -1; p.kneeBend2 = 1; p.look = V(.5f, .4f); return p;
        }
        public static StickPose Win(float t)
        {
            StickPose p = Base(); float b = Mathf.Abs(S(t, 1.1f)) * 16, w = S(t, 1.1f); p.hip = V(w * 7, 50 + b); p.neck = V(-w * 5, 92 + b); p.h1 = p.neck + V(-22 + w * 12, 46); p.h2 = p.neck + V(22 + w * 12, 46); p.armBend1 = 1; p.armBend2 = -1;
            p.f1 = V(-12 + w * 4, 3 + b * (w > 0 ? 1.6f : .7f)); p.f2 = V(12 + w * 4, 3 + b * (w > 0 ? .7f : 1.6f)); p.kneeBend1 = -1; p.kneeBend2 = 1; p.look = V(0, .4f); return p;
        }
        public static StickPose Sit(float t)
        {
            StickPose p = Base(); p.hip = V(0, 6); p.neck = V(-6, 47 + S(t, .4f)); p.h1 = V(-26, 6); p.h2 = V(14, 14); p.f1 = V(28 + S(t, .7f) * 9, -44); p.f2 = V(30 - S(t, .7f) * 9, -44); p.kneeBend1 = 1; p.kneeBend2 = 1; p.look = V(S(t, .11f), .5f); p.head = V(S(t, .17f) * .25f, 1); return p;
        }
        public static StickPose Wave(float t) { StickPose p = Idle(t); p.h2 = p.neck + V(26 + S(t, 2.2f) * 11, 40); p.armBend2 = -1; p.look = V(.1f, 0); return p; }
        public static StickPose Shrug(float t) { StickPose p = Base(); p.neck.y -= 2; p.h1 = V(-34, 88); p.h2 = V(34, 88); p.armBend1 = 1; p.armBend2 = -1; p.look = V(0, 0); p.head = V(.3f, 1); return p; }
        public static StickPose LookAtWatch(float t) { StickPose p = Base(); p.h2 = V(17, 84); p.h1 = V(-4, 74); p.look = V(.7f, -.8f); p.head = V(.35f, 1); return p; }
        public static StickPose Panic(float t) { StickPose p = Slip(t * 1.5f); p.h1 = V(-20 + S(t, 8) * 8, 140); p.h2 = V(20 + S(t, 8, 1) * 8, 140); p.armBend1 = 1; p.armBend2 = -1; p.look = V(S(t, 4), .3f); return p; }
        public static StickPose Bye(float t) { StickPose p = Fall(t); p.h2 = V(22 + S(t, 3.4f) * 15, 146); p.look = V(0, .7f); return p; }
    }
}
