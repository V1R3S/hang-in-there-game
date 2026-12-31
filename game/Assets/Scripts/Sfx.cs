using System.Collections.Generic;
using UnityEngine;

namespace Slap
{
    /// Plays sounds by file name. A missing sound is simply silent.
    public class Sfx : MonoBehaviour
    {
        static Sfx I; readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); AudioSource[] pool; int next; AudioSource slide; float slideWant;
        public static AudioClip Clip(string n) => I.clips.TryGetValue(n, out AudioClip c) ? c : null;

        void Awake()
        {
            I = this; foreach (AudioClip c in GameAssets.It.sounds) if (c != null) clips[c.name] = c;
            pool = new AudioSource[14]; for (int i = 0; i < pool.Length; i++) { pool[i] = gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; pool[i].spatialBlend = 0; }
            slide = gameObject.AddComponent<AudioSource>(); slide.playOnAwake = false; slide.loop = true; slide.clip = Clip("slide");
        }
#if UNITY_EDITOR
        public static System.Action<string, float, float> Heard;       // the capture tool writes down every sound
#endif
        public static void Play(string name, float vol = 1, float pitch = 1, float vary = .05f)
        {
            if (I == null || SaveData.sfx == 2 || !I.clips.TryGetValue(name, out AudioClip c)) return;
#if UNITY_EDITOR
            Heard?.Invoke(name, vol, pitch);
#endif
            if (!MusicSequencer.Allowed) return;      // nothing before the first touch: the browser would keep it and play it late
            AudioSource s = I.pool[I.next]; I.next = (I.next + 1) % I.pool.Length; s.Stop(); s.clip = c; s.time = Skip; s.volume = vol * SaveData.Volume(SaveData.sfx); s.pitch = pitch * Random.Range(1 - vary, 1 + vary); s.Play();
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        const float Skip = .0095f;                             // the browser format puts 10 ms of silence before every sound
#else
        const float Skip = 0;
#endif
        /// 0 = no sliding sound
        public static void Slide(float how) { if (I != null) I.slideWant = how; }
        void Update()
        {
            float v = slideWant * SaveData.Volume(SaveData.sfx) * .5f;
            if (v > 0.01f && slide.clip != null) { slide.volume = v; slide.pitch = .8f + slideWant * .5f; if (!slide.isPlaying) slide.Play(); } else if (slide.isPlaying) slide.Stop();
        }
    }
}
