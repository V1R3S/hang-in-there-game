using System.Runtime.InteropServices;
using UnityEngine;

namespace Slap
{
    /// Talks to the browser. In the Editor it uses normal Unity functions instead.
    public static class Web
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void SlapInputInit();
        [DllImport("__Internal")] static extern int SlapInputPoll(float[] buffer, int max);
        [DllImport("__Internal")] static extern int SlapWasHidden();
        [DllImport("__Internal")] static extern int SlapSave(string key, string value);
        [DllImport("__Internal")] static extern string SlapLoad(string key);
        [DllImport("__Internal")] static extern string SlapQuery();

        public static void Init() => SlapInputInit();
        public static int Poll(float[] buffer) => SlapInputPoll(buffer, buffer.Length / 4);
        public static bool WasHidden() => SlapWasHidden() != 0;
        public static bool Save(string key, string value) => SlapSave(key, value) != 0;
        public static string Load(string key) => SlapLoad(key);
        public static string Query() => SlapQuery();
#else
        static bool down; static Vector2 last;
        public static void Init() { }
        public static int Poll(float[] b)
        {
            Vector2 p = UnityEngine.Input.mousePosition; p.x /= Screen.width; p.y /= Screen.height;
            int n = 0;
            void Add(int type) { b[n * 4] = type; b[n * 4 + 1] = p.x; b[n * 4 + 2] = p.y; b[n * 4 + 3] = 0; n++; }
            if (UnityEngine.Input.GetMouseButtonDown(0)) { Add(0); down = true; }
            else if (down && p != last) Add(1);
            if (UnityEngine.Input.GetMouseButtonUp(0) && down) { Add(2); down = false; }
            last = p;
            return n;
        }
        public static bool WasHidden() => false;
        public static bool Save(string key, string value) { PlayerPrefs.SetString(key, value); return true; }
        public static string Load(string key) => PlayerPrefs.GetString(key, "");
        public static string Query() => "";
#endif
    }
}
