using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Slap
{
    /// All drawings of the pen tool by name. "b88_32" + "_0", "_1", "_2" are three versions of the same drawing.
    public static class Art
    {
        public const float Scale = 1.5f;                       // drawings are saved 1.5 x bigger than the 720 x 1280 screen
        public const float PxPerUnit = 32f;
        public const float Wobble = 4f;                        // the lines move this many dots of the drawing at most (about 1 pixel on the screen). 0 = the page stands still                    // screen pixels per Unity unit
        static readonly Dictionary<string, Sprite> all = new Dictionary<string, Sprite>(600);
        static readonly Dictionary<string, Sprite[]> frames = new Dictionary<string, Sprite[]>(300);
        static readonly Dictionary<string, float> steps = new Dictionary<string, float>(200);
        public static Material Paint, Ink, Pressed, UiPaint, UiInk, UiButton, Line;
        public static Texture2D Page;

        public static void Load(GameAssets g)
        {
            all.Clear(); frames.Clear(); steps.Clear();
            var tex = new Dictionary<string, Texture2D>();
            foreach (Texture2D t in g.atlases) tex[t.name] = t;
            Page = tex["page"];
            Shader.SetGlobalTexture("_PenNoise", tex["noise"]); Shader.SetGlobalFloat("_PenWobble", Wobble);
            foreach (string raw in g.artIndex.text.Split('\n'))
            {
                if (raw.Length < 3 || raw[0] == ';') continue;
                string[] w = raw.TrimEnd().Split(' ');
                Texture2D t = tex["atlas-" + w[1]];
                float F(int i) => float.Parse(w[i], CultureInfo.InvariantCulture);
                float x = F(2), y = F(3), ww = F(4), h = F(5);
                var s = Sprite.Create(t, new Rect(x, t.height - y - h, ww, h), new Vector2(F(6) / ww, 1 - F(7) / h), PxPerUnit * Scale, 0, SpriteMeshType.FullRect);
                s.name = w[0]; all[w[0]] = s;
                if (w.Length > 8) steps[w[0]] = F(8);
            }
            Shader Sh(string n) { foreach (Shader s in g.shaders) if (s.name == n) return s; return Shader.Find(n); }
            Shader sp = Sh("Slap/PenSprite");
            Material M(float mode, float renderer) { var m = new Material(sp); m.SetFloat("_Mode", mode); m.SetFloat("_FromRenderer", renderer); return m; }
            Paint = M(0, 1); Ink = M(1, 1); Pressed = M(2, 1); UiPaint = M(0, 0); UiInk = M(1, 0); UiButton = M(2, 0);
            Line = new Material(Sh("Slap/PenLine"));
            PageMaterial = new Material(Sh("Slap/PenPage")) { mainTexture = Page };
        }
        public static Material PageMaterial;

        public static Sprite Get(string name) => all.TryGetValue(name, out Sprite s) ? s : null;
        public static float Step(string name) => steps.TryGetValue(name, out float f) ? f : 0;

        /// The versions of a drawing for the line boil. A drawing without versions comes back alone.
        public static Sprite[] Frames(string name)
        {
            if (frames.TryGetValue(name, out Sprite[] f)) return f;
            Sprite one = Get(name);
            if (one != null) f = new[] { one }; else { var l = new List<Sprite>(3); for (int i = 0; i < 3; i++) { Sprite s = Get(name + "_" + i); if (s != null) l.Add(s); } f = l.ToArray(); }      // most things have one drawing and stand still
            if (f.Length == 0) Debug.LogWarning("no drawing called " + name + ". Run tools/make");
            return frames[name] = f;
        }

        public static SpriteRenderer Make(string name, Transform parent, int order, Material m = null)
        {
            var o = new GameObject(name); o.transform.SetParent(parent, false);
            var r = o.AddComponent<SpriteRenderer>();
            r.sharedMaterial = m != null ? m : Paint; r.sortingOrder = order;
            Sprite[] f = Frames(name); if (f.Length > 0) r.sprite = f[0];
            return r;
        }
    }
}
