using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Slap
{
    /// A quiet button: a word with a thin line under it, or a small icon. Pressing makes it a little smaller and the line heavier. The action comes 0.08 s after letting go.
    public class PenButton : MonoBehaviour
    {
        static readonly List<PenButton> all = new List<PenButton>(); static PenButton held;
        Image icon, line, frame; PenText word; Vector2 home, area; Action act; float press, wait = -1, show = 1, delay; bool down; string look;
        public RectTransform rt; public Vector2 offset;
        /// while a card lies on the page only its own buttons answer
        public static Transform Only;
        /// a little bigger and smaller, slowly: press me
        public float breathe;
        public string Label { set { if (word != null) word.Text = value; } }

        /// a word. pos = its middle, area = how big the finger area is
        public static PenButton Word(Transform parent, string text, float size, Vector2 pos, Vector2 area, Action act, string card = null)
        {
            PenButton b = New(parent, text, pos, area, act); b.Frame(card); b.word = PenText.Make(b.rt, new Vector2(0, 0), size, text, 0, 0, .3f);
            if (card == "cardfill") b.word.Color(InkSplash.Paper);      // filled with the pen: the word is left white
            if (card != null) return b;
            float w = b.word.TextWidth + size * .9f; b.line = Ui.Img("rule", b.rt, new Vector2(-w / 2, -size * .95f)); b.line.rectTransform.sizeDelta = new Vector2(w, b.line.rectTransform.sizeDelta.y); return b;
        }
        /// the frame around a button, drawn like a ledge. The drawing starts at its top left corner
        void Frame(string card) { if (card == null) return; frame = Ui.Img(card, rt, Vector2.zero); Vector2 s = frame.rectTransform.sizeDelta; frame.rectTransform.anchoredPosition = new Vector2(-(s.x - 14) / 2, (s.y - 22) / 2); }
        /// a small drawing. pos = its middle
        public static PenButton Icon(Transform parent, string drawing, Vector2 pos, Vector2 area, Action act, string card = null)
        {
            PenButton b = New(parent, drawing, pos, area, act); b.Frame(card); b.look = drawing; b.icon = Ui.Img(drawing, b.rt, Vector2.zero); return b;
        }
        static PenButton New(Transform parent, string name, Vector2 pos, Vector2 area, Action act)
        {
            RectTransform g = Ui.Group("button " + name, parent); var b = g.gameObject.AddComponent<PenButton>(); b.rt = g; b.home = pos; b.area = area; b.act = act; g.anchoredPosition = pos; return b;
        }
        public string Look { set { if (look == value || icon == null) return; look = value; Ui.Show(icon, value); LineBoil.Add(icon, value); } }
        void OnEnable() => all.Add(this);
        void OnDisable() { all.Remove(this); if (held == this) held = null; down = false; press = 0; wait = -1; }

        /// comes in after a delay: 0.28 s, 12 pixels up, no bounce
        public void Pop(float after) { show = 0; delay = after; Paint(0, 1); }
        /// there at once
        public void Now() { show = 1; delay = 0; }
        public bool Ready => show >= 1;

        // p = pixels from the middle of the screen
        public static bool Down(Vector2 p)
        {
            for (int i = all.Count - 1; i >= 0; i--) { PenButton b = all[i]; if (b.show < .5f || b.wait >= 0 || !b.Inside(p, 0) || Only != null && !b.rt.IsChildOf(Only)) continue; held = b; b.down = true; Sfx.Play("button_down"); return true; }
            return false;
        }
        public static void Move(Vector2 p) { if (held != null) held.down = held.Inside(p, 22); }
        public static bool Up(Vector2 p)
        {
            if (held == null) return false; PenButton b = held; held = null; bool inside = b.Inside(p, 22); b.down = false;
            if (inside) { b.wait = .08f; Sfx.Play("button_up"); }
            return true;
        }
        public static void Cancel() { if (held != null) { held.down = false; held = null; } }
        bool Inside(Vector2 p, float more) { Vector2 c = Game.I.canvas.InverseTransformPoint(rt.position); return Mathf.Abs(p.x - c.x) < area.x / 2 + more && Mathf.Abs(p.y - c.y) < area.y / 2 + more; }

        void Paint(float a, float thick)
        {
            if (word != null) word.Alpha = a;
            if (icon != null) icon.color = new Color(1, 1, 1, a);
            if (line != null) { line.color = new Color(1, 1, 1, a); line.rectTransform.localScale = new Vector3(1, thick, 1); }
            if (frame != null) frame.color = new Color(1, 1, 1, a);
        }

        void Update()
        {
            float dt = Mathf.Min(Clock.Dt, .05f);
            press = Mathf.MoveTowards(press, down || wait >= 0 ? 1 : 0, dt / .08f);
            float rise = 0;
            if (delay > 0) delay -= dt;
            else if (show < 1) { show = Mathf.Min(1, show + dt / .28f); }
            float k = 1 - Mathf.Pow(1 - show, 3); rise = (1 - k) * -12;
            rt.localScale = Vector3.one * (1 - press * .04f + breathe * (1 - press)); rt.anchoredPosition = home + offset + new Vector2(0, rise);
            Paint(delay > 0 ? 0 : k, 1 + press * 1.2f);
            if (wait >= 0) { wait -= dt; if (wait < 0) act?.Invoke(); }
        }
    }
}
