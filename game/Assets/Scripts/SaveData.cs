using System.Globalization;
using UnityEngine;

namespace Slap
{
    /// Best results, seen cards and sound settings. If the browser does not allow saving, they live until the page closes.
    public static class SaveData
    {
        const string Key = "slapjam4";
        public static float bestPart, bestTime;               // 0..1, seconds (0 = never won)
        public static int music, sfx;                         // 0 = 100%, 1 = 60%, 2 = off
        public static int seen;                               // one bit per card, bit 0 = how to play

        public static void Load()
        {
            string s = ""; try { s = Web.Load(Key) ?? ""; } catch { }
            string[] w = s.Split(';'); if (w.Length < 5) return;
            float F(int i) => float.TryParse(w[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : 0;
            bestPart = Mathf.Clamp01(F(0)); bestTime = Mathf.Max(0, F(1)); music = Mathf.Clamp((int)F(2), 0, 2); sfx = Mathf.Clamp((int)F(3), 0, 2); seen = (int)F(4);
        }
        public static void Save()
        {
            try { Web.Save(Key, string.Format(CultureInfo.InvariantCulture, "{0:0.0000};{1:0.000};{2};{3};{4}", bestPart, bestTime, music, sfx, seen)); } catch { }
        }
        public static bool Seen(int card) => (seen & 1 << card) != 0;
        public static void See(int card) { seen |= 1 << card; Save(); }
        public static float Volume(int step) => step == 0 ? 1f : step == 1 ? .6f : 0f;
    }
}
