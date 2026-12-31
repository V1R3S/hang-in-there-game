#if SLAP_TOOLS || UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Scripting;

namespace Slap
{
    /// Only in test builds and in the Editor: tuning panel (?tune=1), playing bot (?bot=1), start section (?section=2), and the capture tool.
    [Preserve]
    public class TestTools : MonoBehaviour
    {
        Game g; public bool botOn; public float react = 0.30f; List<Act> plan; int at, count; float t; bool flying, pressed; int fails;

        void Start()
        {
            g = Game.I; g.tap = Step; string q = Web.Query();
            if (q.Contains("bot=1")) { StartCoroutine(PlayForever()); }
            int k = q.IndexOf("section="); if (k >= 0) StartCoroutine(Begin(q[k + 8] - '0'));
#if UNITY_EDITOR
            string file = Path.Combine(Application.dataPath, "../../tools/out/shots.txt"); if (Application.isBatchMode && File.Exists(file)) StartCoroutine(Script(File.ReadAllText(file)));
#endif
        }

        /// Called by tune.js: "gravity=900"
        [Preserve]
        public void Tune(string s)
        {
            string[] w = s.Split('='); var f = typeof(TuningData).GetField(w[0]); if (f == null) return;
            if (f.FieldType == typeof(bool)) f.SetValue(g.T, w[1] == "1" || w[1] == "true"); else f.SetValue(g.T, float.Parse(w[1], CultureInfo.InvariantCulture));
        }

        IEnumerator Begin(int s) { SaveData.seen = 255; Cards.PracticeShown = true; yield return new WaitForSecondsRealtime(1); g.StartRun(); while (!g.ShowHero || g.screen != Game.Screen.Play) yield return null; yield return new WaitForSecondsRealtime(.6f); if (s > 1) Section(s); }
        public void Section(int s) { g.world.StartAt(s); g.world.events.Clear(); InkSplash.I.Set(g.world.stage); g.ViewY = g.world.camY; g.hero.Snap(); plan = null; }
        IEnumerator PlayForever() { yield return Begin(1); botOn = true; while (true) { yield return new WaitForSecondsRealtime(4); if (g.world.phase == Phase.Won) { Web.Save("slapbot", g.world.runTime.ToString(CultureInfo.InvariantCulture)); g.world.Press(g.world.time, 90, 160); g.world.Release(g.world.time, 90, 160); plan = null; } } }

        // ---- the bot plays with the same finger as a person: press, drag, let go, press again at the wall
        void Step(World w, int i)
        {
            if (!botOn || w.phase == Phase.Dying || w.phase == Phase.Dropping || w.phase == Phase.Won) { if (w.phase != Phase.Playing) plan = null; return; }
            if (w.phase == Phase.Ready) { if (count++ < 50) return; count = 0; Bot.Wake2(w); plan = null; return; }
            if (plan == null)
            {
                if (w.surface < 0 || w.hero == Hero.PullingUp) return; var b = new Bot { react = react, budget = 4000 }; plan = b.Solve(w, w.level.lineY[w.stage + 1], out Node best);
                if (plan == null) { if (fails++ > 3) { botOn = false; Debug.LogWarning("bot: " + b.trouble); } return; } fails = 0; at = 0; Next();
            }
            if (at >= plan.Count) { if (w.surface >= 0 && w.hero != Hero.PullingUp) plan = null; return; }
            Act a = plan[at]; float len = w.T.dragNone + (w.T.dragFull - w.T.dragNone) * a.power + .001f, s = w.T.dragToward ? 1 : -1, dx = s * len * Mathf.Cos(a.angle * Mathf.Deg2Rad), dy = s * len * Mathf.Sin(a.angle * Mathf.Deg2Rad);
            if (!flying)
            {
                if (count == 0) w.Press(w.time, 90, 160);
                float k = Mathf.Clamp01(t / (a.wait * .8f)); k = k * k * (3 - 2 * k);
                if (t < a.wait) { w.Move(w.time, 90 + dx * k, 160 + dy * k); t += World.Dt; count++; return; }
                float l2 = Mathf.Sqrt(dx * dx + dy * dy); w.Move(w.time, 90 + dx, 160 + dy); w.Release(w.time + .0001, 90 + dx, 160 + dy); flying = true; pressed = false; t = World.Dt; return;
            }
            bool down = t > World.Dt * 3 && w.surface >= 0 && (w.hero == Hero.Attached || w.hero == Hero.Standing);
            if (down) { if (pressed) w.Release(w.time, 90, 160); at++; Next(); if (at < plan.Count) Step(w, i); return; }
            if (a.pressAt >= 0 && !pressed && t >= a.pressAt) { w.Press(w.time, 90, 160); pressed = true; }
            t += World.Dt;
        }
        void Next() { flying = false; pressed = false; t = 0; count = 0; }

#if UNITY_EDITOR
        // ---- the capture tool: reads tools/out/shots.txt, one command per line
        RenderTexture rt; Texture2D tex; string folder; int frame; bool film; string filmName;
        void Snap(string path)
        {
            Camera c = g.cam; c.targetTexture = rt; c.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(false); RenderTexture.active = null;
            byte[] b = film && path.EndsWith(".jpg") ? tex.EncodeToJPG(94) : tex.EncodeToPNG(); Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllBytes(path, b);
        }
        void Size(int w, int h) { rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); tex = new Texture2D(w, h, TextureFormat.RGB24, false); g.cam.targetTexture = rt; }
        IEnumerator Wait(float s) { int n = Mathf.Max(1, Mathf.RoundToInt(s * 60)); for (int i = 0; i < n; i++) { yield return null; if (film) { sound.WriteLine(string.Format(CultureInfo.InvariantCulture, "state,{0},{1},{2:0.00}", g.screen == Game.Screen.Menu ? 1 : 0, g.world.section, g.world.phase == Phase.Playing ? g.world.clock : 10)); Snap($"{folder}/{filmName}/{frame++:0000}.jpg"); } } }
        StreamWriter sound;

        IEnumerator Script(string text)
        {
            Time.captureDeltaTime = 1 / 60f; Cards.PracticeShown = true; folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/out/shots")); Size(720, 1280); SaveData.seen = 255; Game.NoTour = true; SaveData.bestPart = .41f; SaveData.bestTime = 0; yield return Wait(.1f);
            foreach (string raw in text.Split('\n'))
            {
                string[] c = raw.Trim().Split(' '); if (c[0].Length == 0 || c[0][0] == '#') continue; float F(int i) => float.Parse(c[i], CultureInfo.InvariantCulture); World w = g.world;
                switch (c[0])
                {
                    case "size": Size((int)F(1), (int)F(2)); yield return Wait(.05f); break;
                    case "seed": Random.InitState((int)F(1)); break;
                    case "wait": yield return Wait(F(1)); break;
                    case "shot": yield return null; Snap($"{folder}/{c[1]}.png"); break;
                    case "film": film = true; filmName = c[1]; frame = 0; if (Directory.Exists($"{folder}/{filmName}")) Directory.Delete($"{folder}/{filmName}", true); Directory.CreateDirectory($"{folder}/{filmName}"); sound = new StreamWriter($"{folder}/{filmName}/sound.csv"); Sfx.Heard = (n, v, p) => { if (film) sound.WriteLine(string.Format(CultureInfo.InvariantCulture, "play,{0},{1},{2:0.00},{3:0.000}", frame, n, v, p)); }; break;
                    case "cut": film = false; sound.Close(); break;
                    case "start": g.StartRun(); while (g.screen == Game.Screen.Menu || g.Gliding) yield return Wait(.02f); yield return Wait(.05f); break;
                    case "tour": Game.NoTour = false; g.StartRun(); Game.NoTour = true; break;      // PLAY with the trip up the shaft; go on with "wait"
                    case "menu": g.ToMenu(); break;
                    case "section": Section((int)F(1)); g.hud.ShowHearts(); yield return Wait(.1f); break;
                    case "bot": botOn = c[1] == "on"; if (c.Length > 2) react = F(2); plan = null; Next(); break;
                    case "until": { float lim = 30; while (lim > 0 && !Reached(c)) { yield return Wait(1 / 60f); lim -= 1 / 60f; } if (lim <= 0) Debug.LogWarning("[shots] never: " + raw); break; }
                    case "press": w.Press(w.time, 90, 160); break;
                    case "drag": { float a = F(1) * Mathf.Deg2Rad, l = w.T.dragNone + (w.T.dragFull - w.T.dragNone) * F(2) + .01f; if (!w.held) w.Press(w.time, 90, 160); for (int i = 1; i <= 9; i++) { float k = i / 9f; w.Move(w.time, w.held ? w.anchorX - l * k * Mathf.Cos(a) : 90, w.held ? w.anchorY - l * k * Mathf.Sin(a) : 160); yield return Wait(1 / 60f); } w.Move(w.time, w.anchorX - l * Mathf.Cos(a), w.anchorY - l * Mathf.Sin(a)); yield return Wait(1 / 60f); break; }
                    case "release": w.Release(w.time, w.fingerX, w.fingerY); yield return Wait(1 / 60f); break;
                    case "clock": w.clock = F(1); break;
                    case "hearts": w.hearts = (int)F(1); break;
                    case "put": w.x = F(1); w.y = F(2); w.hero = Hero.Flying; w.surface = -1; w.vx = c.Length > 3 ? F(3) : 0; w.vy = c.Length > 4 ? F(4) : 0; break;
                    case "die": w.Die((Cause)System.Enum.Parse(typeof(Cause), c[1])); break;
                    case "cam": w.camY = g.ViewY = F(1); break;
                    case "pause": g.Pause(); break;
                    case "resume": g.Resume(); break;
                    case "touch": if (g.screen == Game.Screen.Menu) g.menus.TouchMain(new Vector2(F(1), F(2))); else g.menus.TouchPause(new Vector2(F(1), F(2))); break;
                    case "forget": SaveData.seen = 0; Cards.PracticeShown = false; break;
                    case "play": g.Play(); break;                 // like the PLAY button: the first time the three cards come
                    case "card": g.cards.Tap(); break;            // a press on the open card
                    case "wipe": SaveData.bestPart = 0; SaveData.bestTime = 0; SaveData.Save(); g.ghost.Forget(); g.ToMenu(); break;      // no best and no pencil man from an earlier filming
                    case "hidehud": g.hud.Visible = false; break;
                    case "log": Debug.Log($"[shots] {w.phase} {w.hero} s{w.section} x={w.x:0.0} y={w.y:0.0} clock={w.clock:0.00} run={w.runTime:0.00} hearts={w.hearts} cause={w.cause} surface={w.surface}"); break;
                    case "texts": foreach (var q in FindObjectsByType<PenText>(FindObjectsInactive.Include)) Debug.Log($"[shots] text '{q.Text}' active={q.isActiveAndEnabled} canvas={q.canvas} verts={(q.canvasRenderer.GetMesh() ? q.canvasRenderer.GetMesh().vertexCount : -1)} mats={q.canvasRenderer.materialCount} tex={q.mainTexture} cull={q.canvasRenderer.cull} depth={q.canvasRenderer.absoluteDepth} col={q.color} mat={q.material} pos={q.transform.position}"); break;
                    default: Debug.LogWarning("[shots] unknown: " + raw); break;
                }
            }
            film = false; Debug.Log("[shots] done"); UnityEditor.EditorApplication.Exit(0);
        }
        bool Reached(string[] c)
        {
            World w = g.world; switch (c[1]) { case "section": return w.stage >= int.Parse(c[2]); case "zone": return w.section >= int.Parse(c[2]); case "phase": return w.phase.ToString() == c[2]; case "hero": return w.hero.ToString() == c[2]; case "y": return w.y >= float.Parse(c[2], CultureInfo.InvariantCulture); case "fuse": return w.surface >= 0 && w.surface < w.state.Length && w.state[w.surface].fuse > 0 && w.state[w.surface].fuse < float.Parse(c[2], CultureInfo.InvariantCulture); case "timer": return w.surface >= 0 && w.surface < w.state.Length && w.state[w.surface].timer > float.Parse(c[2], CultureInfo.InvariantCulture); case "catch": return w.CatchPossible(); } return true;
        }
#endif
    }
}
#endif
