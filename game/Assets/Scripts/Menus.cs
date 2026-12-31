using UnityEngine;
using UnityEngine.UI;

namespace Slap
{
    /// Main menu and pause menu. The main menu is the first screen of the level itself, and you can already play in it: the floor and two ledges are there to practise.
    public class Menus : MonoBehaviour
    {
        RectTransform main, pause, drift; PenText title, sub, note; Image dash, veil; PenButton play, mMusic, mSfx, pResume, pRestart, pMenu, pMusic, pSfx; float t, leave = -1, pauseT, dim = 1; Game g;
        readonly RectTransform[] doodles = new RectTransform[18]; readonly Graphic[] doodleG = new Graphic[18];
        /// bottom of the screen in the menu, in game units: the same place where a run starts
        public const float CamY = World.StartCam;
        const float Written = 1.5f;                              // seconds until everything is on the page
        const float DriftSpeed = 16, DriftHigh = 1480;           // the small drawings behind the pause menu: pixels per second, and after how many pixels they come again

        public void Build(Transform canvas)
        {
            g = Game.I;
            main = Ui.Group("Main menu", canvas);
            title = PenText.Make(main, new Vector2(0, 38), 34, GameName.Title, 0, 0, .19f);
            dash = Ui.Img("goal", main, new Vector2(-360, (World.PracticeLine - CamY) * 4 - 640)); dash.type = Image.Type.Filled; dash.fillMethod = Image.FillMethod.Horizontal; dash.fillOrigin = 0;
            note = PenText.Make(main, new Vector2(0, -354), 12, "", 0, 0, .34f);
            // PLAY is one wide button, and the two sound buttons sit right under it: one block, nothing stranded in a corner
            play = PenButton.Word(main, "PLAY", 40, new Vector2(0, -372), new Vector2(330, 104), () => g.Play(), "cardfill");
            mMusic = Sound(main, new Vector2(-84, -466), true, "cardhalf"); mSfx = Sound(main, new Vector2(84, -466), false, "cardhalf");
            sub = PenText.Make(main, new Vector2(0, -596), 14, "", 0, 0, .34f);

            pause = Ui.Group("Pause menu", canvas); pause.gameObject.SetActive(false);
            veil = Ui.Plain(pause, new Vector2(1600, 2600)); veil.color = new Color(InkSplash.Paper.r, InkSplash.Paper.g, InkSplash.Paper.b, .9f);
            // quiet small drawings drift down behind the words, so the page is not dead while the game waits
            drift = Ui.Group("Drift", pause);
            for (int i = 0; i < doodles.Length; i++)
            {
                int kind = (i * 5 + i / 3) % 8; Graphic gr;
                if (kind >= 6) gr = PenText.Make(drift, Vector2.zero, kind == 6 ? 30 : 20, kind == 6 ? "10" : "+10", 0, 0, .1f); else gr = Ui.Img("doodle" + kind, drift, Vector2.zero);
                doodleG[i] = gr; doodles[i] = gr.rectTransform; float row = i / 3, col = i % 3; doodles[i].anchoredPosition = new Vector2(Mathf.Clamp(-190 + col * 190 + ((int)row % 2 == 0 ? -40 : 40) + Mathf.Sin(i * 12.9f) * 28, -262, 262), 640 - row * (DriftHigh / 6) - Mathf.Cos(i * 7.3f) * 40); doodles[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(i * 3.7f) * 9);
            }
            pResume = PenButton.Word(pause, "RESUME", 26, new Vector2(0, 150), new Vector2(340, 96), () => g.Resume());
            pRestart = PenButton.Word(pause, "RESTART", 26, new Vector2(0, 54), new Vector2(340, 96), () => g.Restart());
            pMenu = PenButton.Word(pause, "MENU", 26, new Vector2(0, -42), new Vector2(340, 96), () => g.ToMenu());
            pMusic = Sound(pause, new Vector2(-84, -160), true, "cardhalf"); pSfx = Sound(pause, new Vector2(84, -160), false, "cardhalf");
            Sounds();
        }
        PenButton Sound(Transform parent, Vector2 p, bool music, string card) => PenButton.Icon(parent, music ? "music0" : "sfx0", p, new Vector2(160, 84), () => { if (music) SaveData.music = (SaveData.music + 1) % 3; else SaveData.sfx = (SaveData.sfx + 1) % 3; SaveData.Save(); Sounds(); }, card);
        void Sounds() { mMusic.Look = pMusic.Look = "music" + SaveData.music; mSfx.Look = pSfx.Look = "sfx" + SaveData.sfx; }

        public void OpenMain()
        {
            main.gameObject.SetActive(true); t = 0; leave = -1; dim = 1; main.anchoredPosition = Vector2.zero; g.hud.timeUp = 0;
            play.Pop(Written - .25f); mMusic.Pop(Written - .12f); mSfx.Pop(Written - .06f); Sounds(); sub.Text = "";
            Draw();
        }
        /// the name lifts away, and the big number becomes the clock
        public void CloseMain() { if (leave < 0) leave = 0; g.hud.timeUp = 0; }
        public bool MainOpen => main.gameObject.activeSelf;

        public void OpenPause() { pause.gameObject.SetActive(true); pauseT = 0; Sounds(); pResume.Pop(0); pRestart.Pop(.04f); pMenu.Pop(.08f); pMusic.Pop(.12f); pSfx.Pop(.16f); veil.color = new Color(InkSplash.Paper.r, InkSplash.Paper.g, InkSplash.Paper.b, 0); }
        public void ClosePause() { pause.gameObject.SetActive(false); }
        public void TouchPause(Vector2 p) { }
        /// a press anywhere finishes the writing at once
        public void TouchMain(Vector2 p) { if (t < Written) { t = Written; play.Now(); mMusic.Now(); mSfx.Now(); } }

        void Draw()
        {
            float k = leave < 0 ? 1 : 1 - Mathf.Clamp01(leave / .3f), e = k * k, late = Mathf.Clamp01((t - Written) / .3f);
            title.Show = Mathf.Clamp01((t - .45f) / .5f); title.Alpha = e * dim; sub.Alpha = e * late * .75f; note.Alpha = e * late * .7f;
            dash.fillAmount = Mathf.Clamp01((t - 1f) / .32f); dash.color = new Color(1, 1, 1, e);
            main.anchoredPosition = new Vector2(0, (1 - e) * 14);
            g.hud.menuFade = Mathf.Clamp01((t - .08f) / .5f);
        }

        void Update()
        {
            float dt = Mathf.Min(Clock.Dt, .05f);
            if (pause.gameObject.activeSelf)
            {
                pauseT += dt; float a = Mathf.Clamp01(pauseT / .16f); veil.color = new Color(InkSplash.Paper.r, InkSplash.Paper.g, InkSplash.Paper.b, .9f * a);
                for (int i = 0; i < doodles.Length; i++)
                {
                    Vector2 p = doodles[i].anchoredPosition; p.y -= DriftSpeed * dt; if (p.y < -DriftHigh / 2) p.y += DriftHigh; doodles[i].anchoredPosition = p;
                    float near = Mathf.Clamp01((Mathf.Abs(p.x) - 110) / 90 + Mathf.Clamp01((Mathf.Abs(p.y - 10) - 250) / 120));      // paler where the words are
                    Color c = doodleG[i].color; c.a = a * Mathf.Lerp(.07f, .2f, near); doodleG[i].color = c;
                }
            }
            if (!main.gameObject.activeSelf) return;
            t += dt;
            if (leave >= 0) { leave += dt; Draw(); if (leave > .3f) { main.gameObject.SetActive(false); leave = -1; } return; }
            Draw(); play.breathe = t > Written ? .022f * (.5f + .5f * Mathf.Sin((t - Written) * 3.2f)) : 0;
            // the name steps back when he starts to practise, so the room is read first
            dim = Mathf.MoveTowards(dim, g.world.phase == Phase.Ready ? 1 : .3f, dt * 3);
            g.hud.menuCount = Mathf.Max(.01f, g.world.clock);      // the clock of the practice room is the real one
            if (g.cards.Open) return;
            if (!Cards.PracticeShown && t > Written + .5f) g.cards.OpenPractice();
        }
    }
}
