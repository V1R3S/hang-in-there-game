using UnityEngine;

namespace Slap
{
    public enum Mood { Calm, Worried, Scared, Happy, Effort, Dizzy, Dead, Smug }

    /// The stickman as a small skeleton, drawn with pen strokes in code. Units: screen pixels, feet at (0,0), y up, looking right.
    public class StickmanRig : MonoBehaviour
    {
        public const int Head = 0, Neck = 1, Hip = 2, E1 = 3, H1 = 4, E2 = 5, H2 = 6, K1 = 7, F1 = 8, K2 = 9, F2 = 10, Count = 11;
        public static readonly int[,] Bones = { { Neck, Hip }, { Neck, E1 }, { E1, H1 }, { Hip, K1 }, { K1, F1 }, { Hip, K2 }, { K2, F2 }, { Neck, E2 }, { E2, H2 } };
        public const float Upper = 27, Lower = 28, Thigh = 28, Shin = 28, Spine = 42, NeckLen = 17, HeadR = 12.5f, Limb = 5.4f;
        public const float Size = .6f;                     // poses are written for a man of 130 pixels. He is drawn this much smaller

        public Vector2[] J = new Vector2[Count];           // where every joint is now
        public Vector2 look = new Vector2(1, .3f);
        public Mood mood;
        public float openHands;                            // 0..1
        public float sweat;                                // 0..1: a drop runs down beside his head
        public float hatch;                                // 0..1 how much of him is burnt black
        public bool silhouette;                            // black with white blinking eyes
        public float alpha = 1;
        public float zoom = 1;
        public int part;                                   // 0 = all of him, 1 = only head, chest and arms, 2 = only hips and legs (cut in two at the dead line)
        public float ghost;                                // 0 = drawn normally, else how strong the trace is
        PenLines pen; MeshRenderer rend; float wobbleSeed; int lastWobble = -1; readonly float[] shake = new float[64];

        public static StickmanRig Make(string name, Transform parent, int order)
        {
            var o = new GameObject(name); o.transform.SetParent(parent, false);
            var r = o.AddComponent<StickmanRig>(); r.pen = new PenLines();
            o.AddComponent<MeshFilter>().sharedMesh = r.pen.mesh; r.rend = o.AddComponent<MeshRenderer>(); r.rend.sharedMaterial = Art.Line; r.rend.sortingOrder = order;
            r.Pose(StickPose.Idle(0), 1);
            return r;
        }
        public bool Visible { get => rend.enabled; set => rend.enabled = value; }
        public int Order { set => rend.sortingOrder = value; }

        /// Two-part limb: finds the elbow or knee. bend: +1 or -1
        static Vector2 Joint(Vector2 a, ref Vector2 b, float l1, float l2, float bend)
        {
            Vector2 d = b - a; float len = Mathf.Max(d.magnitude, 0.01f), max = l1 + l2 - 0.5f;
            if (len > max) { b = a + d / len * max; d = b - a; len = max; }
            float x = Mathf.Clamp((l1 * l1 - l2 * l2 + len * len) / (2 * len), -l1, l1), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
            Vector2 u = d / len; return a + u * x + new Vector2(-u.y, u.x) * h * bend;
        }

        /// Move towards a pose. k = 1 jumps there at once.
        public void Pose(StickPose p, float k, float mirror = 1, float turn = 0, float sx = 1, float sy = 1)
        {
            Vector2 hip = p.hip, neck = hip + (p.neck - hip).normalized * Spine, h1 = p.h1, h2 = p.h2, f1 = p.f1, f2 = p.f2;
            Vector2 e1 = Joint(neck, ref h1, Upper, Lower, p.armBend1), e2 = Joint(neck, ref h2, Upper, Lower, p.armBend2), k1 = Joint(hip, ref f1, Thigh, Shin, p.kneeBend1), k2 = Joint(hip, ref f2, Thigh, Shin, p.kneeBend2);
            Vector2 head = neck + p.head.normalized * NeckLen;
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn); Vector2 mid = new Vector2(0, 52);
            void Put(int i, Vector2 q)
            {
                q.x *= mirror * sx; q.y *= sy; q -= mid; q = new Vector2(q.x * c - q.y * s, q.x * s + q.y * c) + mid;
                J[i] = Vector2.Lerp(J[i], q, k);
            }
            Put(Head, head); Put(Neck, neck); Put(Hip, hip); Put(E1, e1); Put(H1, h1); Put(E2, e2); Put(H2, h2); Put(K1, k1); Put(F1, f1); Put(K2, k2); Put(F2, f2);
            look = Vector2.Lerp(look, new Vector2(p.look.x * mirror, p.look.y), Mathf.Min(1, k * 1.5f));
        }

        void LateUpdate() { if (rend.enabled) Draw(); }

        /// Small, with the proportions of an adult: the head is solid ink with two paper dots. Mood shows in the pose, not in a face.
        public void Draw()
        {
            int w = (int)(Clock.Now * 6);
            if (w != lastWobble) { lastWobble = w; for (int i = 0; i < shake.Length; i++) shake[i] = Random.Range(-1f, 1f); }
            pen.Clear();
            float z = zoom * Size; byte al = (byte)(alpha * 255);
            Color32 ink = silhouette ? new Color32(18, 14, 24, al) : new Color32(0, 0, 0, al), paper = new Color32(250, 249, 246, al);
            Vector2 P(int i) => J[i] * z;
            if (ghost > 0) { Trace(z); pen.Apply(); return; }
            bool Has(int i) => part == 0 || i == 0 || (part == 1 ? i == 1 || i == 2 || i >= 7 : i >= 3 && i <= 6);
            Vector2 cut = (P(Neck) + P(Hip)) / 2; Vector2 A(int i) => i == 0 && part == 2 ? cut : P(Bones[i, 0]); Vector2 B(int i) => i == 0 && part == 1 ? cut : P(Bones[i, 1]);
            for (int i = 0; i < 9; i++) if (Has(i)) pen.Line(A(i), B(i), (Limb + 6.5f) * z, paper);
            if (part != 2) pen.Dot(P(Head), (HeadR + 3.4f) * z, (HeadR + 3.4f) * z, paper);
            for (int i = 0; i < 9; i++)
            {
                if (!Has(i)) continue;
                Vector2 a = A(i), b = B(i), m = (a + b) / 2;      // straight and crisp: he moves enough by himself
                float t = (i == 0 ? Limb + .8f : Limb) * z; pen.Line(a, m, t, ink); pen.Line(m, b, t, ink);
            }
            if (part == 2) { pen.Apply(); return; }
            if (openHands > 0.05f)
                for (int q = 0; q < 2; q++)
                {
                    int h = q == 0 ? H1 : H2, e = q == 0 ? E1 : E2; Vector2 d = (J[h] - J[e]).normalized;
                    for (int f = -1; f <= 1; f++) { float a = f * .7f; Vector2 r = new Vector2(d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a), d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a)); pen.Line(P(h), P(h) + r * 9 * openHands * z, 2.6f * z, ink); }
                }
            Face(P(Head), z, ink, paper, al);
            pen.Apply();
        }

        /// a quick pale copy that stays behind him
        void Trace(float z)
        {
            Color32 c = new Color32((byte)Mathf.Clamp(ghost * 255, 4, 255), 0, 0, 255);
            for (int i = 0; i < 9; i++) pen.Line(J[Bones[i, 0]] * z, J[Bones[i, 1]] * z, 2.6f * z, c);
            pen.Dot(J[Head] * z, HeadR * z, HeadR * z, c);
        }

        void Face(Vector2 c, float z, Color32 ink, Color32 paper, byte al)
        {
            float R = HeadR * z; pen.Dot(c, R, R, ink);
            Color32 eye = silhouette ? new Color32(255, 255, 255, al) : paper; Vector2 L = new Vector2(look.x * 3.4f, look.y * 2.6f) * z;
            bool blink = silhouette ? Mathf.Repeat(Clock.Now * 3.2f, 1) < .3f : mood != Mood.Dead && Mathf.Repeat(Clock.Now + wobbleSeed, 3.1f) < .1f;
            if (sweat > .05f) { float f = Mathf.Repeat(Clock.Now * 1.7f + wobbleSeed, 1); Vector2 d = c + new Vector2(-(R + 4.5f * z), R * .7f - f * 13 * z); byte a2 = (byte)(al * sweat * Mathf.Clamp01((1 - f) * 3)); pen.Dot(d, 2.6f * z, 3.6f * z, new Color32(paper.r, paper.g, paper.b, a2)); pen.Dot(d, 1.5f * z, 2.5f * z, new Color32(ink.r, ink.g, ink.b, a2)); }
            if (blink) return;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 e = c + new Vector2(i * 4.6f * z, 1.5f * z) + L;
                if (mood == Mood.Dead || mood == Mood.Dizzy) pen.Line(e + new Vector2(-2.4f * z, 0), e + new Vector2(2.4f * z, 0), 1.7f * z, eye);
                else { float big = silhouette || mood == Mood.Scared ? 1.4f : 1; pen.Dot(e, 2.1f * z * big, 2.5f * z * big, eye); }
            }
        }
    }
}
