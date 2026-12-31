using UnityEngine;
using UnityEngine.UI;

namespace Slap
{
    /// Big scratched numbers: the clock, percent, time. Uses the drawings d0..d9 d. d% d+ and the red ones h4..h1.
    public class PenNumber : MonoBehaviour
    {
        Image[] img; string text = "", kind = "d"; public RectTransform rt; Color? ink; float alpha = 1;
        public static PenNumber Make(Transform parent, Vector2 pos, float scale, int max = 6)
        {
            var o = new GameObject("number", typeof(RectTransform)); o.transform.SetParent(parent, false); var n = o.AddComponent<PenNumber>(); n.rt = (RectTransform)o.transform; n.rt.anchoredPosition = pos; n.rt.localScale = Vector3.one * scale;
            n.img = new Image[max]; for (int i = 0; i < max; i++) { n.img[i] = Ui.Img("d0", n.transform, Vector2.zero, Art.UiPaint); n.img[i].enabled = false; }
            return n;
        }
        public void Set(string t, string k = "d", Color? c = null)
        {
            if (t == text && k == kind && c == ink) return; text = t; kind = k; ink = c; float w = 0; const float gap = 24;
            for (int i = 0; i < t.Length; i++) w += Art.Step(k + t[i] + "_0") + gap; float x = -(w - gap) / 2;
            for (int i = 0; i < img.Length; i++)
            {
                bool on = i < t.Length; img[i].enabled = on; if (!on) { LineBoil.Remove(img[i]); continue; }
                string n = k + t[i]; Ui.Show(img[i], n); LineBoil.Add(img[i], n); img[i].rectTransform.anchoredPosition = new Vector2(x, 0); x += Art.Step(n + "_0") + gap;
                img[i].material = c.HasValue ? Art.UiInk : Art.UiPaint;
            }
            Alpha = alpha;
        }
        public float Alpha { set { alpha = value; foreach (Image i in img) { Color c = ink ?? Color.white; c.a = value; i.color = c; } } }
    }

    /// Small helpers to put pen drawings on the canvas. Positions in pixels from the middle of the 720 x 1280 screen.
    public static class Ui
    {
        public static Image Img(string name, Transform parent, Vector2 pos, Material m = null)
        {
            var o = new GameObject(name, typeof(RectTransform)); o.transform.SetParent(parent, false); var i = o.AddComponent<Image>(); i.raycastTarget = false; i.material = m ?? Art.UiPaint; i.rectTransform.anchoredPosition = pos; Show(i, name); LineBoil.Add(i, name); return i;
        }
        public static void Show(Image i, string name)
        {
            Sprite[] f = Art.Frames(name); if (f.Length == 0) { i.enabled = false; return; }
            Sprite s = f[0]; i.sprite = s; i.rectTransform.sizeDelta = s.rect.size / Art.Scale; i.rectTransform.pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
        }
        static Sprite white;
        /// a plain rectangle in one color (for the paper that lies over the game in the pause menu)
        public static Image Plain(Transform parent, Vector2 size)
        {
            if (white == null) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f));
            var o = new GameObject("plain", typeof(RectTransform)); o.transform.SetParent(parent, false); var i = o.AddComponent<Image>(); i.raycastTarget = false; i.sprite = white; i.rectTransform.sizeDelta = size; return i;
        }
        public static RectTransform Group(string name, Transform parent) { var o = new GameObject(name, typeof(RectTransform)); o.transform.SetParent(parent, false); return (RectTransform)o.transform; }
    }
}
