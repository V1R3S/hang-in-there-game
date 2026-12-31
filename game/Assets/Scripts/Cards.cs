using System;
using UnityEngine;
using UnityEngine.UI;

namespace Slap
{
    /// Paper cards that lie on the page and explain the game. One the first time the menu opens (practice first),
    /// three the first time PLAY is pressed (the clock, the move, what kills him). Each is shown once.
    public class Cards : MonoBehaviour
    {
        public const int PracticeSeen = 1, IntroSeen = 2;      // bits in SaveData.seen
        public static bool PracticeShown;                        // the card PRACTICE FIRST comes every time the game is opened, once
        static readonly string[] Title = { "PRACTICE FIRST", "THROW", "CATCH", "ON A WALL" };
        static readonly string[] Body =
        {
            "THIS ROOM IS FOR PRACTICE.\nLEARN THE THROW AND THE CATCH.\nPRESS PLAY WHEN YOU ARE READY.",
            "HOLD ANYWHERE ON THE SCREEN.\nPULL BACK LIKE A SLINGSHOT.\nLET GO. HE FLIES THE OTHER WAY.\nA LONGER PULL THROWS FURTHER.",
            "IN THE AIR HE DOES NOT HOLD ON.\nPRESS AGAIN WHEN HE TOUCHES\nA WALL OR AN EDGE.\nTOO EARLY OR TOO LATE, HE SLIPS.",
            "ON A WALL HE SLIDES DOWN.\nHOLD, PULL BACK, LET GO AGAIN\nTO JUMP OFF IT.\nTHE TWO OUTER WALLS ARE SLIPPERY."
        };
        static readonly string[] Button = { "TRY IT", "NEXT", "NEXT", "START" };
        const float Guard = .45f;                                // a press this soon after a card came is not meant for it

        RectTransform root, sheet; Image veil; PenText title, count, body, foot; PenButton next; readonly RectTransform[] art = new RectTransform[4];
        // the cards are alive: the real stickman plays on them. He is drawn over the canvas and moves with the sheet
        StickmanRig man; Image ring; PenText say; readonly Image[] dots = new Image[7];
        int page = -1, state, target; float t, open, move; bool first; Action done; Game g;      // state: 0 lies still, 1 is pulled away, 2 is laid down
        const float Away = .2f, Down = .3f;
        public bool Open => root != null && root.gameObject.activeSelf;

        public void Build(Transform canvas)
        {
            g = Game.I; root = Ui.Group("Cards", canvas); veil = Ui.Plain(root, new Vector2(1600, 2600)); sheet = Ui.Group("Sheet", root);
            Ui.Img("cardbig", sheet, new Vector2(-290, 410));
            count = PenText.Make(sheet, new Vector2(0, 366), 13, "", 0, 0, .34f); title = PenText.Make(sheet, new Vector2(0, 310), 30, "", 0, 0, .19f);
            Image under = Ui.Img("rule", sheet, new Vector2(-60, 272)); under.rectTransform.sizeDelta = new Vector2(120, under.rectTransform.sizeDelta.y);
            body = PenText.Make(sheet, new Vector2(0, -112), 16, "", 0, 0, .26f); foot = PenText.Make(sheet, new Vector2(0, -176), 15, "", 0, 0, .3f);
            next = PenButton.Word(sheet, "NEXT", 32, new Vector2(0, -296), new Vector2(330, 104), Next, "cardfill");
            for (int i = 0; i < 4; i++) art[i] = Ui.Group("Art " + i, sheet);
            Room(art[0]); Throw(art[1]); Climb(art[2]); Wall(art[3]);
            for (int i = 0; i < dots.Length; i++) { dots[i] = Ui.Img("touch1", sheet, Vector2.zero); dots[i].rectTransform.localScale = Vector3.one * .16f; dots[i].enabled = false; }
            ring = Ui.Img("touch1", sheet, Vector2.zero); say = PenText.Make(sheet, Vector2.zero, 14, "", 0, 0, .3f); ring.enabled = false;
            man = StickmanRig.Make("card man", null, 130); man.Visible = false;
            root.gameObject.SetActive(false);
        }

        /// a small practice room: the floor and two ledges. He jumps around in it
        void Room(RectTransform p)
        {
            p.anchoredPosition = new Vector2(0, 110);
            Image f = Ui.Img("rule", p, new Vector2(-230, -86)); f.rectTransform.sizeDelta = new Vector2(460, f.rectTransform.sizeDelta.y);
            Ui.Img("cardledge", p, new Vector2(-215, -20)).rectTransform.localScale = Vector3.one * .6f; Ui.Img("cardledge", p, new Vector2(30, 46)).rectTransform.localScale = Vector3.one * .8f;
        }
        /// close up: he throws himself from one ledge to the edge of the next, holds on and pulls himself up. A finger shows when to press
        void Climb(RectTransform p)
        {
            p.anchoredPosition = new Vector2(0, 110);
            Ui.Img("cardledge", p, new Vector2(-270, -75)).rectTransform.localScale = Vector3.one * .85f; Ui.Img("cardledge", p, new Vector2(20, 45)).rectTransform.localScale = Vector3.one * .9f;
        }
        /// the throw, close up: two ledges
        void Throw(RectTransform p)
        {
            p.anchoredPosition = new Vector2(0, 110);
            Ui.Img("cardledge", p, new Vector2(-250, -85)).rectTransform.localScale = Vector3.one * .85f; Ui.Img("cardledge", p, new Vector2(40, 20)).rectTransform.localScale = Vector3.one * .9f;
        }
        /// a tall block to hold on to, a ledge to start from and one to reach
        void Wall(RectTransform p)
        {
            p.anchoredPosition = new Vector2(0, 110);
            Ui.Img("cardwall", p, new Vector2(60, 110)); Ui.Img("cardledge", p, new Vector2(-250, -95)).rectTransform.localScale = Vector3.one * .7f; Ui.Img("cardledge", p, new Vector2(-245, 52)).rectTransform.localScale = Vector3.one * .7f;
        }

        public void OpenPractice() { PracticeShown = true; done = null; Show(0); }
        public void OpenIntro(Action then) { done = then; Show(1); }
        public void Close() { if (man != null) man.Visible = false; if (!Open) return; root.gameObject.SetActive(false); PenButton.Only = null; page = -1; state = 0; }
        /// a press beside the button turns the card too
        public void Tap() { if (t > Guard && state == 0) { Sfx.Play("button_up"); Next(); } }

        void Show(int p)
        {
            page = p; t = 0; first = !Open; if (first) { open = 0; root.gameObject.SetActive(true); } PenButton.Only = root; state = 2; move = 0; Sfx.Play("card_in", .6f);
            for (int i = 0; i < 4; i++) art[i].gameObject.SetActive(i == p); say.Text = ""; say.Alpha = 0;
            title.Text = Title[p]; body.Text = Body[p]; next.Label = Button[p]; count.Text = p == 0 ? "" : p + " / 3"; next.Pop(.3f);
            foot.Text = "";
            Draw();
        }

        /// the sheet is pulled off the page to the left; then the next one is laid down, or the page is free again
        void Next() { if (state != 0) return; state = 1; move = 0; target = page == 0 || page == 3 ? -1 : page + 1; }
        void Gone()
        {
            if (target > 0) { Show(target); return; }
            if (page == 0) { SaveData.See(PracticeSeen); Close(); }
            else { SaveData.See(IntroSeen); Action a = done; done = null; Close(); a?.Invoke(); }
        }

        void Draw()
        {
            // paper: the first sheet is laid on the page from below, a little crooked. A used sheet is pulled away to the left, and the next one slides in from the right
            float fade = Mathf.Clamp01(open / .22f), x = 0, y = 30, rot = 0;
            if (state == 1) { float k = Mathf.Clamp01(move / Away), e = k * k; x = -e * 900; y = 30 - e * 70; rot = e * 11; if (target < 0) fade *= 1 - k; }
            else if (state == 2) { float k = Mathf.Clamp01(move / Down), e = 1 - Mathf.Pow(1 - k, 3); if (first) { y = 30 - (1 - e) * 1250; rot = (1 - e) * -7; } else { x = (1 - e) * 900; y = 30 + (1 - e) * 50; rot = (1 - e) * -9; } }
            veil.color = new Color(InkSplash.Paper.r, InkSplash.Paper.g, InkSplash.Paper.b, .92f * fade); sheet.anchoredPosition = new Vector2(x, y); sheet.localRotation = Quaternion.Euler(0, 0, rot);
            title.Show = Mathf.Clamp01(t / .3f); count.Alpha = .55f; body.Alpha = Mathf.Clamp01((t - .1f) / .25f) * .9f; foot.Alpha = Mathf.Clamp01((t - .2f) / .25f) * .7f;
            Live();
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Vector2 Arc(Vector2 a, Vector2 b, float k, float high) => Vector2.Lerp(a, b, k) + Vector2.up * (4 * k * (1 - k) * high);
        static float In(float u, float from, float to) => Mathf.Clamp01((u - from) / (to - from));

        /// The stickman on the card, and the finger that plays him. Places are pixels on the drawing of the card (its middle = 0, 0).
        /// The finger is a ring: empty = not on the screen, filled = pressing. A word beside it says what it does.
        void Live()
        {
            bool on = page >= 0; man.Visible = on; if (!on) return;
            Vector2 at = Vector2.zero, ringAt = Vector2.zero, o = art[page].anchoredPosition; StickPose q = StickPose.Idle(t); float mirror = 1, zoom = 1, alpha = 1, ringA = 0, aim = 0, blend = 1 - Mathf.Exp(-30 * Mathf.Min(Clock.Dt, .05f)); Mood mood = Mood.Calm;
            bool down = false; string word = ""; Vector2 arcA = Vector2.zero, arcB = Vector2.zero; float arcH = 0;
            if (page == 0)
            {
                // he plays in the practice room: floor, left ledge, right ledge, and down again
                Vector2 F = V(-10, -86), A = V(-145, -16), B = V(123, 50); zoom = .8f; float u = Mathf.Repeat(t, 6.4f);
                void Hop(float t0, Vector2 a, Vector2 b, float high, ref Vector2 pos, ref StickPose pose, ref float mir)
                {
                    Vector2 d = (b - a + Vector2.up * high * 2).normalized; float side = Mathf.Sign(d.x);
                    if (u < t0 + .5f) { pos = a; pose = StickPose.Aim(new Vector2(Mathf.Abs(d.x), d.y), In(u, t0, t0 + .4f), t); mir = side; }
                    else { float k = In(u, t0 + .5f, t0 + 1.15f); pos = Arc(a, b, k, high); pose = k < .55f ? StickPose.Rise(t) : StickPose.Fall(t); mir = side; }
                }
                if (u < .5f) at = F;
                else if (u < 1.65f) Hop(.5f, F, A, 46, ref at, ref q, ref mirror);
                else if (u < 2.1f) { at = A; q = StickPose.Land(1 - In(u, 1.65f, 1.95f)); mirror = -1; }
                else if (u < 3.25f) Hop(2.1f, A, B, 52, ref at, ref q, ref mirror);
                else if (u < 4.3f) { at = B; q = u < 3.5f ? StickPose.Land(1 - In(u, 3.25f, 3.5f)) : StickPose.Win(t); mood = Mood.Happy; }
                else if (u < 5.45f) Hop(4.3f, B, F, 30, ref at, ref q, ref mirror);
                else { at = F; q = u < 5.75f ? StickPose.Land(1 - In(u, 5.45f, 5.75f)) : StickPose.Proud(t); }
            }
            else if (page == 1)
            {
                // THROW. The finger goes down anywhere, pulls back, lets go: he flies the other way
                Vector2 S = V(-160, -79), T = V(130, 24), r0 = V(70, -62), r1 = V(22, -112); zoom = 1.25f; float u = Mathf.Repeat(t, 5.2f), pull = Mathf.SmoothStep(0, 1, In(u, .8f, 1.6f));
                down = u > .4f && u < 1.9f; word = u < .4f ? "" : u < .8f ? "HOLD" : u < 1.9f ? "PULL BACK" : u < 2.7f ? "LET GO" : "";
                ringAt = Vector2.Lerp(r0, r1, pull); ringA = In(u, .15f, .4f) * (1 - In(u, 2.3f, 2.7f));
                if (u < 1.9f) { at = S; if (u > .8f) { q = StickPose.Aim(new Vector2(.74f, .67f), pull, t); mood = Mood.Effort; } aim = pull * (1 - In(u, 1.8f, 1.9f)); arcA = S + V(0, 44); arcB = T + V(0, 30); arcH = 62; }
                else if (u < 2.6f) { float k = In(u, 1.9f, 2.6f); at = Arc(S, T, k, 62); q = k < .55f ? StickPose.Rise(t) : StickPose.Fall(t); }
                else { at = T; q = u < 2.9f ? StickPose.Land(1 - In(u, 2.6f, 2.9f)) : StickPose.Win(t); mood = Mood.Happy; }
                alpha = In(u, 0, .25f) * (1 - In(u, 4.8f, 5.2f));
            }
            else if (page == 2)
            {
                // CATCH. He flies to the edge of a ledge. The finger presses when he touches it: he holds on and pulls himself up
                Vector2 S = V(-175, -69), H = V(5, -41), T = V(68, 49); zoom = 1.25f; float u = Mathf.Repeat(t, 5.0f);
                bool press = u > 1.5f && u < 2.2f; down = u > .3f && u < .9f || press; word = u < .9f ? "" : u < 1.5f ? "WAIT..." : press ? "PRESS NOW" : "";
                ringAt = V(170, -66); ringA = In(u, .1f, .3f) * (1 - In(u, 2.4f, 2.7f));
                if (u < .9f) { at = S; q = StickPose.Aim(new Vector2(.72f, .69f), In(u, .3f, .8f), t); mood = Mood.Effort; }
                else if (u < 1.5f) { float k = In(u, .9f, 1.5f); at = Arc(S, H, k, 70); q = k < .6f ? StickPose.Rise(t) : StickPose.Reach(t); }
                else if (u < 2.4f) { at = H; q = StickPose.Hang(t, 0); mood = Mood.Effort; }
                else if (u < 2.8f) { float k = In(u, 2.4f, 2.8f), up = Mathf.SmoothStep(0, 1, k / .62f), ov = Mathf.SmoothStep(0, 1, (k - .42f) / .58f); at = new Vector2(Mathf.Lerp(H.x, T.x, ov), Mathf.Lerp(H.y, T.y, up)); q = StickPose.PullUp(Mathf.SmoothStep(0, 1, k)); mood = Mood.Effort; blend = 1; }
                else { at = T; q = u < 3.2f ? StickPose.Idle(t) : StickPose.Win(t); mood = Mood.Happy; }
                alpha = In(u, 0, .25f) * (1 - In(u, 4.6f, 5.0f));
            }
            else
            {
                // ON A WALL. He catches the wall, slides down it, and throws himself off again to the ledge behind him
                Vector2 S = V(-185, -90), W0 = V(46, 14), W1 = V(46, -42), T = V(-190, 56), r0 = V(186, -70), r1 = V(226, -112); zoom = 1.1f; float u = Mathf.Repeat(t, 6.6f), pull = Mathf.SmoothStep(0, 1, In(u, 2.6f, 3.3f));
                bool press = u > 1.5f && u < 1.9f, hold = u > 2.4f && u < 3.5f; down = u > .3f && u < .9f || press || hold;
                word = u < .9f ? "" : u < 1.5f ? "" : u < 1.9f ? "PRESS" : u < 2.4f ? "HE SLIDES" : u < 2.6f ? "HOLD" : u < 3.5f ? "PULL BACK" : u < 4.2f ? "LET GO" : "";
                ringAt = hold || u >= 3.5f ? Vector2.Lerp(r0, r1, pull) : r0; ringA = In(u, .1f, .3f) * (1 - In(u, 4f, 4.3f));
                if (u < .9f) { at = S; q = StickPose.Aim(new Vector2(.8f, .6f), In(u, .3f, .8f), t); mood = Mood.Effort; }
                else if (u < 1.5f) { float k = In(u, .9f, 1.5f); at = Arc(S, W0, k, 60); q = k < .6f ? StickPose.Rise(t) : StickPose.Reach(t); }
                else if (u < 3.5f) { at = Vector2.Lerp(W0, W1, In(u, 1.6f, 3.4f)); q = hold && u > 2.6f ? StickPose.HangAim(new Vector2(-.62f, .78f), pull, t) : StickPose.Hang(t, 1); mood = Mood.Effort; if (hold) { aim = pull * (1 - In(u, 3.4f, 3.5f)); arcA = W1 + V(-14, 40); arcB = T + V(0, 30); arcH = 64; } }
                else if (u < 4.2f) { float k = In(u, 3.5f, 4.2f); at = Arc(W1, T, k, 64); q = k < .55f ? StickPose.Rise(t) : StickPose.Fall(t); mirror = -1; }
                else { at = T; mirror = -1; q = u < 4.5f ? StickPose.Land(1 - In(u, 4.2f, 4.5f)) : StickPose.Win(t); mood = Mood.Happy; }
                alpha = In(u, 0, .25f) * (1 - In(u, 6.2f, 6.6f));
            }
            man.zoom = zoom; man.alpha = alpha; man.mood = mood; man.Pose(q, t < .05f ? 1 : blend, mirror);
            man.transform.SetPositionAndRotation(sheet.TransformPoint(new Vector3(at.x + o.x, at.y + o.y, 0)), sheet.rotation);
            // the finger and its word
            ring.enabled = page > 0; Ui.Show(ring, down ? "touch1" : "touch0"); ring.rectTransform.anchoredPosition = ringAt + o; ring.color = new Color(1, 1, 1, ringA * .95f); ring.rectTransform.localScale = Vector3.one * (down ? 1.25f : 1.1f);
            if (word.Length > 0) say.Text = word; say.rectTransform.anchoredPosition = ringAt + o + V(0, 44); say.Alpha = Mathf.MoveTowards(say.color.a, word.Length > 0 && page > 0 ? ringA : 0, Clock.Dt * 8);
            // where he will fly: a row of dots that grows with the pull
            for (int i = 0; i < dots.Length; i++) { float k = (i + 1f) / (dots.Length + 1); bool show = aim > k * .9f; dots[i].enabled = show; if (show) { dots[i].rectTransform.anchoredPosition = Arc(arcA, arcB, k * .8f, arcH) + o; dots[i].color = new Color(1, 1, 1, .55f * alpha); } }
        }

        void Update()
        {
            if (!Open) return; float dt = Mathf.Min(Clock.Dt, .05f); t += dt; open += dt; move += dt;
            if (state == 2 && move >= Down) state = 0;
            if (state == 1 && move >= Away) { Draw(); Gone(); return; }
            Draw();
        }
    }
}
