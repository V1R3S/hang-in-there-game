using UnityEngine;

namespace Slap
{
    /// The pen of the section, and the watercolor that floods the page when he crosses a line.
    public class InkSplash : MonoBehaviour
    {
        public struct Pen { public Color ink, soft, pale, paint, paint2; }
        static Color C(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
        public static readonly Pen[] Pens =
        {
            default,
            new Pen { ink = C(0x1B1A3E), soft = C(0x4A4A78), pale = C(0xC4D6E8), paint = C(0x1B1A3E), paint2 = C(0x1B1A3E) },
            new Pen { ink = C(0x0F2568), soft = C(0x34509A), pale = C(0xB8CCEE), paint = C(0xE5383B), paint2 = C(0xB81E28) },
            new Pen { ink = C(0x2E155C), soft = C(0x59408E), pale = C(0xD2C2EC), paint = C(0xF2A900), paint2 = C(0xE8590C) }
        };
        /// Every stretch between two lines has its own pen, so crossing a line is seen at once. Index = the stretch, 1..8. No red and no orange: those belong to the dangers.
        public static readonly Pen[] Stage =
        {
            default,
            new Pen { ink = C(0x1B1A3E), soft = C(0x4A4A78), pale = C(0xC4D6E8) },      // 1 ink blue
            new Pen { ink = C(0x0B4A4F), soft = C(0x3C7A7F), pale = C(0xA9E0D6) },      // 2 teal
            new Pen { ink = C(0x0F2568), soft = C(0x34509A), pale = C(0xB0C6F2) },      // 3 royal blue
            new Pen { ink = C(0x1F4A1C), soft = C(0x4F7C4B), pale = C(0xC2E6AE) },      // 4 green
            new Pen { ink = C(0x5A1F5E), soft = C(0x8A4E8E), pale = C(0xEBC2EA) },      // 5 plum
            new Pen { ink = C(0x2E155C), soft = C(0x59408E), pale = C(0xCDBBF0) },      // 6 violet
            new Pen { ink = C(0x4A3410), soft = C(0x7C6338), pale = C(0xEADBA8) },      // 7 sepia
            new Pen { ink = C(0x141414), soft = C(0x4C4C4C), pale = C(0xD4D4D4) }       // 8 black
        };
        public static readonly Color Paper = C(0xFAF9F6), Red = C(0xE5383B);
        public static readonly Color BombRed = C(0xE5383B), Fire = C(0xF2A900), FireCore = C(0xE8590C);
        public static InkSplash I;
        public int section = 1;                 // the stretch whose pen is on the page now, 1..8
        const float FloodTime = 0.35f, Far = 1000f;
        float t = 99, dry; int old = 1; Vector2 from;
        Transform page;

        public Color InkNow => Stage[section].ink;
        static int Zone(int stage) { Level l = Game.I != null && Game.I.world != null ? Game.I.world.level : null; return l == null ? 1 : l.zone[Mathf.Clamp(stage, 1, l.stages)]; }

        void Awake()
        {
            I = this;
            var o = new GameObject("Page"); page = o.transform;
            var m = new Mesh(); float w = 13, h = 22;
            m.vertices = new[] { new Vector3(-w, -h), new Vector3(w, -h), new Vector3(w, h), new Vector3(-w, h) }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.bounds = new Bounds(Vector3.zero, Vector3.one * 100);
            o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = Art.PageMaterial; r.sortingOrder = -100;
            Set(1);
        }

        /// Change the pen at once (start, respawn).
        public void Set(int s) { s = Mathf.Clamp(s, 1, Stage.Length - 1); section = old = s; t = 99; Apply(); }

        /// Let the new color run over the page from this point (Unity units).
        public void Flood(int s, Vector2 at) { s = Mathf.Clamp(s, 1, Stage.Length - 1); old = section; section = s; from = at; t = 0; dry = 1; Apply(); }

        void Apply()
        {
            Pen a = Stage[old], b = Stage[section];
            Shader.SetGlobalColor("_InkA", a.ink); Shader.SetGlobalColor("_InkB", b.ink);
            Shader.SetGlobalColor("_SoftA", a.soft); Shader.SetGlobalColor("_SoftB", b.soft);
            Shader.SetGlobalColor("_PaleA", a.pale); Shader.SetGlobalColor("_PaleB", b.pale);
            Shader.SetGlobalColor("_Paper", Paper);
            Shader.SetGlobalColor("_PickA", Pick(Zone(old))); Shader.SetGlobalColor("_PickB", Pick(Zone(section)));
            Tick();
        }
        static Color Pick(int s) => new Color(s == 1 ? 1 : 0, s == 2 ? 1 : 0, s == 3 ? 1 : 0, 0);

        void Tick()
        {
            float k = Mathf.Clamp01(t / FloodTime);
            float r = t > 50 ? Far : Mathf.Lerp(-6, 56, 1 - Mathf.Pow(1 - k, 1.7f));
            if (k >= 1) { old = section; r = Far; }
            float wet = t > 50 ? 0 : k < 1 ? 1 : Mathf.Pow(Mathf.Clamp01(1 - (t - FloodTime) / .55f), 1.5f);
            Shader.SetGlobalVector("_Flood", new Vector4(from.x, from.y, r, wet));
        }

        void LateUpdate()
        {
            if (t < 50) { t += Clock.Dt; Tick(); if (t > 3) t = 99; }
            Vector3 c = Game.I.cam.transform.position;
            page.position = new Vector3(c.x, c.y, 0);
            Shader.SetGlobalFloat("_PageShift", c.y * 0.3f);          // the brush strokes are a bit further away than the blocks
        }
    }
}
