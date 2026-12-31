using UnityEngine;
using UnityEngine.UI;

namespace Slap
{
    /// How to play, without stopping the game: one short sentence at a time, only in the very first run.
    public class Hints : MonoBehaviour
    {
        PenText line; Image ring, strip; int step; float t, show; bool done => SaveData.Seen(0); Game g;
        static readonly string[] How = { "HOLD, PULL BACK, LET GO", "PRESS WHEN YOU TOUCH A WALL", "EVERY LINE = +10 SECONDS, +1 HEART" };

        public void Build(Transform canvas)
        {
            g = Game.I; RectTransform r = Ui.Group("Hints", canvas); strip = Ui.Plain(r, new Vector2(10, 46)); strip.color = new Color(0, 0, 0, 0); line = PenText.Make(r, new Vector2(0, -372), 20, "", 0, 0, .3f); ring = Ui.Img("touch1", r, Vector2.zero); ring.enabled = false; line.Alpha = 0;
        }
        public void On(Ev e)
        {
            if (done) return;
            if (step == 0 && (e == Ev.Throw || e == Ev.BlastThrow)) Next();
            else if (step == 1 && (e == Ev.Catch || e == Ev.PerfectCatch || e == Ev.EdgeCatch)) Next();
            else if (step == 2 && e == Ev.LineCrossed) { Next(); SaveData.See(0); }
        }
        void Next() { step++; t = 0; }

        void Update()
        {
            float dt = Mathf.Min(Clock.Dt, .05f); bool on = !done && step < 3 && g.screen == Game.Screen.Play && !g.Gliding && g.world.phase != Phase.Dropping;
            if (on && show <= 0) line.Text = How[step];
            show = Mathf.MoveTowards(show, on && t > .25f && line.Text == How[Mathf.Min(step, 2)] ? 1 : 0, dt / .28f); t += dt;
            line.Alpha = show; line.rectTransform.anchoredPosition = new Vector2(0, -372 - (1 - show) * 10);
            strip.rectTransform.sizeDelta = new Vector2(Mathf.Min(line.TextWidth + 40, 632), 42); strip.rectTransform.anchoredPosition = line.rectTransform.anchoredPosition; strip.color = new Color(InkSplash.Paper.r, InkSplash.Paper.g, InkSplash.Paper.b, show * .86f);
            // the first one also shows the move: a finger goes down, pulls back, lets go
            bool move = on && step == 0 && show > .5f; ring.enabled = move;
            if (move) { float u = Mathf.Repeat(t, 2f), pull = Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - .35f) / .7f)); bool down = u > .2f && u < 1.3f; Ui.Show(ring, down ? "touch1" : "touch0"); ring.rectTransform.anchoredPosition = new Vector2(80 - pull * 70, -455 - pull * 80); ring.color = new Color(1, 1, 1, Mathf.Clamp01(u / .2f) * Mathf.Clamp01((1.7f - u) / .3f) * .85f); }
        }
    }
}
