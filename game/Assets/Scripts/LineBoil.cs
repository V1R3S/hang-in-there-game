using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Slap
{
    /// Switches between the versions of every drawing about 6 times per second, like a flipbook.
    public class LineBoil : MonoBehaviour
    {
        struct Item { public SpriteRenderer r; public Image i; public Sprite[] f; public int off; }
        static readonly List<Item> items = new List<Item>(256);
        public static int Frame { get; private set; }
        public const float PerSecond = 4f;

        public static void Add(SpriteRenderer r, string name) { Remove(r); Sprite[] f = Art.Frames(name); if (f.Length > 0) { r.sprite = f[0]; if (f.Length > 1) items.Add(new Item { r = r, f = f, off = items.Count }); } }
        public static void Add(Image r, string name) { Remove(r); Sprite[] f = Art.Frames(name); if (f.Length > 0) { r.sprite = f[Frame % f.Length]; if (f.Length > 1) items.Add(new Item { i = r, f = f, off = 0 }); } }
        public static void Remove(Object o) { for (int k = items.Count - 1; k >= 0; k--) if ((items[k].r != null && items[k].r == o) || (items[k].i != null && items[k].i == o)) items.RemoveAt(k); }
        public static void Clear() => items.Clear();

        void Update()
        {
            int f = (int)(Clock.Now * PerSecond);
            if (f == Frame) return;
            Frame = f;
            for (int k = 0; k < items.Count; k++)
            {
                Item t = items[k];
                if (t.r != null) { if (t.r.isVisible && t.r.enabled) t.r.sprite = t.f[(f + t.off) % t.f.Length]; }
                else if (t.i != null && t.i.isActiveAndEnabled) t.i.sprite = t.f[f % t.f.Length];
            }
        }
    }
}
