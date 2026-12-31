using UnityEngine;

namespace Slap
{
    /// Plays short single notes in a 16-step pattern. The tempo can change at any moment, the pitch never does.
    public class MusicSequencer : MonoBehaviour
    {
        public static MusicSequencer I;
        public enum Mode { Menu, Game, Pause, Card }
        public static bool Allowed;                    // browsers allow sound only after the first touch
        public Mode mode = Mode.Menu; public int section = 1; public float clock = 10;
        const double Ahead = 0.2; const float Rush = .5f;
        // one digit per step = note 0..7, dot = pause. Several lines sound together
        static readonly string[][] Patterns =
        {
            new[] { "0...4...2...5...", "........7......." },                                             // menu
            new[] { "0.2.4.2.0.2.5.4.", "7.......6......." },                                             // black / white
            new[] { "0.2.4.2.5.4.2.4.", "7...6...7..5.6..", "..4...5...4...5." },                         // red / cyan
            new[] { "0242024250425242", "7.6.7.5.7.6.5.6.", "4...5...4...7..." }                          // purple / yellow
        };
        static readonly float[] Bpm = { 96, 120, 138, 156 };
        AudioClip[] notes; AudioClip click, tap; AudioSource[] pool; int next, step; double when = -1; float rush, bpmNow = 96; int skip;
        public float Tempo => bpmNow;

        void Start()
        {
            I = this; notes = new AudioClip[8]; for (int i = 0; i < 8; i++) notes[i] = Sfx.Clip("note" + i); click = Sfx.Clip("click"); tap = Sfx.Clip("tap");
            pool = new AudioSource[28]; for (int i = 0; i < pool.Length; i++) { pool[i] = gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; pool[i].spatialBlend = 0; }
        }
        /// on a death the music skips one beat
        public void SkipBeat() => skip = 4;

        void Update()
        {
            if (!Allowed) { when = -1; return; }
            double now = AudioSettings.dspTime;
            if (when < now - 0.05) when = now + 0.06;                                  // start, or the page was asleep
            int s = mode == Mode.Menu ? 0 : section;
            float want = mode == Mode.Menu ? 0 : Mathf.Clamp01((5.5f - clock) / 4.5f) * Bpm[s] * Rush;      // from 5 seconds on it runs away, up to half as fast again at the last second
            rush = want > rush ? Mathf.MoveTowards(rush, want, Clock.Dt * 90) : Mathf.MoveTowards(rush, want, Clock.Dt * 60 / (4 * 60f / Mathf.Max(60, bpmNow)));      // falls back over one bar
            bpmNow = (Bpm[s] + rush) * (mode == Mode.Pause ? .5f : 1);
            while (when < now + Ahead) { PlayStep(s); when += 60.0 / bpmNow / 4; step = (step + 1) & 15; }
        }

        void PlayStep(int s)
        {
            if (skip > 0) { skip--; return; }
            if (mode == Mode.Card && (step & 3) != 0) return;
            float v = SaveData.Volume(SaveData.music) * (mode == Mode.Pause ? .5f : 1); if (v <= 0) return;
            string[] p = Patterns[s]; float accent = step % 4 == 0 ? 1 : .72f;
            for (int i = 0; i < p.Length; i++) { char c = p[i][step]; if (c != '.') At(notes[c - '0'], v * accent * (i == 0 ? .5f : .3f)); }
            if (s > 0 && rush > 8 && step % 2 == 0) At(click, v * Mathf.Min(.5f, rush / 90f));      // and a clock ticks on top of it, louder and louder
            if (s > 0) { if (step % 4 == 0) At(tap, v * .3f); if (step % 2 == 1 && s > 1 || step % 4 == 2) At(click, v * .16f); }
        }
        void At(AudioClip c, float vol) { if (c == null) return; AudioSource a = pool[next]; next = (next + 1) % pool.Length; a.Stop(); a.clip = c; a.volume = vol; a.PlayScheduled(when); }
    }
}
