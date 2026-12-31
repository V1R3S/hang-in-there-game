using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Slap
{
    /// Small text in our own pen handwriting (tools/pen/letters.py). Capital letters only.
    [RequireComponent(typeof(CanvasRenderer))]
    public class PenText : MaskableGraphic
    {
        string text = ""; float size = 30; const float Baked = 40, Space = 2.2f / 6; float Gap = 1.15f / 6; float wrap; int align; float show = 1;
        static Sprite[,] glyphs; static float[] adv;
        public override Texture mainTexture { get { Load(); return glyphs['A', 0] != null ? glyphs['A', 0].texture : s_WhiteTexture; } }

        static void Load()
        {
            if (glyphs != null) return; glyphs = new Sprite[128, 2]; adv = new float[128];
            for (int c = 33; c < 127; c++) for (int v = 0; v < 2; v++) { glyphs[c, v] = Art.Get("g" + c + "_" + v); if (v == 0) adv[c] = Art.Step("g" + c + "_0") / Baked; }
        }
        /// track = extra room between the letters, in parts of the letter height
        public static PenText Make(Transform parent, Vector2 pos, float size, string text = "", float wrap = 0, int align = 0, float track = .2f)
        {
            var o = new GameObject("text", typeof(RectTransform)); o.transform.SetParent(parent, false); var t = o.AddComponent<PenText>(); t.raycastTarget = false; t.material = Art.UiPaint;
            t.rectTransform.anchoredPosition = pos; t.rectTransform.sizeDelta = new Vector2(100, 100); t.size = size; t.wrap = wrap; t.align = align; t.Gap = 1.15f / 6 + track; t.Text = text; return t;
        }
        public string Text { get => text; set { value = (value ?? "").ToUpperInvariant(); if (value == text) return; text = value; SetVerticesDirty(); } }
        public float Size { set { size = value; SetVerticesDirty(); } }
        /// 0..1: how many of the letters are written yet
        public float Show { set { if (value == show) return; show = value; SetVerticesDirty(); } }
        public float Alpha { set { Color c = color; if (c.a == value) return; c.a = value; color = c; } }
        public float TextWidth => Width(text);
        /// use a fixed pen color instead of the one of the section
        public void Color(Color c) { material = Art.UiInk; color = c; }

        float Width(string s) { Load(); float w = 0; foreach (char c in s) w += (c == ' ' ? Space : adv[c & 127]) + Gap; return Mathf.Max(0, w - Gap) * size; }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Load(); var lines = new List<string>();
            foreach (string part in text.Split('\n'))
            {
                string now = "";
                foreach (string word in part.Split(' ')) { string t = now.Length > 0 ? now + " " + word : word; if (wrap > 0 && now.Length > 0 && Width(t) > wrap) { lines.Add(now); now = word; } else now = t; }
                lines.Add(now);
            }
            float lh = size * 1.7f, y = (lines.Count - 1) * lh / 2 - size / 2; int n = 0, all = 0, seen = 0; foreach (string l in lines) all += l.Length; int max = show >= 1 ? all : Mathf.CeilToInt(all * Mathf.Clamp01(show)); float k = size / Baked / Art.Scale; Color32 col = color;
            foreach (string l in lines)
            {
                float x = align == 0 ? -Width(l) / 2 : 0;
                foreach (char ch in l)
                {
                    if (seen++ >= max) break;
                    if (ch == ' ') { x += (Space + Gap) * size; continue; }
                    Sprite s = glyphs[ch & 127, n++ % 2]; if (s == null) continue;
                    Rect r = s.rect; Vector2 p = s.pivot; float x0 = x - p.x * k, y0 = y - p.y * k, x1 = x0 + r.width * k, y1 = y0 + r.height * k; float tw = s.texture.width, th = s.texture.height; int i = vh.currentVertCount;
                    vh.AddVert(new Vector3(x0, y0), col, new Vector2(r.xMin / tw, r.yMin / th)); vh.AddVert(new Vector3(x0, y1), col, new Vector2(r.xMin / tw, r.yMax / th)); vh.AddVert(new Vector3(x1, y1), col, new Vector2(r.xMax / tw, r.yMax / th)); vh.AddVert(new Vector3(x1, y0), col, new Vector2(r.xMax / tw, r.yMin / th));
                    vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3); x += (adv[ch & 127] + Gap) * size;
                }
                y -= lh;
            }
        }
    }
}
