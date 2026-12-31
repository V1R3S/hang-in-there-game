using UnityEngine;
using UnityEngine.UI;

namespace Slap
{
    /// The clock (a big thin number on the paper, behind the level, with a small line under it that runs out), the lives, pause button, +10, percent and time.
    public class Hud : MonoBehaviour
    {
        World w; Image heart, halfL, halfR; PenText lives, gain, top, skip; float gainT = 9, topPunch, skipA, nameA, nameT; int topShown = -1; PenText title; const float NameY = -440; float heartsT = 9, breakT = 9, livesPunch; int shownLives = -1; PenNumber big; PenText plus, best, small, zone; float plusT = 9, punch, zoneT = 9, bigT = 9, startT = 9; public PenButton pause; RectTransform root, play;
        readonly SpriteRenderer[] digit = new SpriteRenderer[2]; SpriteRenderer bar; Transform clock; float strength = 1, menuK = 1; string shown = "";
        /// the main menu shows this number in full ink (below 0 = the real clock)
        public float menuCount = -1; public float menuFade = 1;
        /// 0..1: time is up in the menu, the number grows and shakes
        public float timeUp;
        const float ClockY = 300, ClockH = 230, Pale = .22f, Fresh = .62f, MenuY = 344, MenuBig = 1.3f, BarLong = 150;
        static readonly Vector2 Heart0 = new Vector2(-282, 590);      // inside the shaft: the wall line is at -320

        public void Build(World world, Transform canvas)
        {
            w = world; root = Ui.Group("HUD", canvas); play = Ui.Group("HUD play", root);
            clock = new GameObject("Clock").transform; clock.SetParent(Game.I.cam.transform, false); clock.localPosition = new Vector3(0, (640 - ClockY) / 32f, 10);
            for (int i = 0; i < 2; i++) { digit[i] = Art.Make("d0", clock, -60); digit[i].enabled = false; }
            bar = Art.Make("rule", clock, -60);
            // lives: a hollow heart, drawn quickly in one go like with a pencil, and the number beside it
            heart = Ui.Img("heartline", play, Heart0, Art.UiInk); heart.color = InkSplash.Red; heart.type = Image.Type.Filled; heart.fillMethod = Image.FillMethod.Radial360; heart.fillOrigin = (int)Image.Origin360.Top; heart.fillClockwise = false;
            lives = PenText.Make(play, Heart0 + new Vector2(26, 0), 24, "3", 0, 1, .12f);
            gain = PenText.Make(play, Heart0 + new Vector2(90, 0), 22, "+1", 0, 1, .1f); gain.Color(InkSplash.Red); gain.enabled = false;
            top = PenText.Make(play, new Vector2(0, 596), 20, "", 0, 0, .16f);
            title = PenText.Make(root, new Vector2(0, NameY), 34, GameName.Title, 0, 0, .19f); title.transform.SetAsFirstSibling();      // after PLAY the name is written in the ground under the floor, and stays there
            skip = PenText.Make(root, new Vector2(0, -560), 13, "PRESS TO SKIP", 0, 0, .34f); skip.Alpha = 0;
            halfL = Ui.Img("heart_l", play, Vector2.zero, Art.UiInk); halfR = Ui.Img("heart_r", play, Vector2.zero, Art.UiInk); halfL.enabled = halfR.enabled = false;
            pause = PenButton.Icon(play, "pause", new Vector2(296, 588), new Vector2(124, 124), () => Game.I.Pause());
            plus = PenText.Make(root, Vector2.zero, 36, "+10", 0, 0, .1f); plus.enabled = false;
            big = PenNumber.Make(root, new Vector2(0, 60), .5f, 6); best = PenText.Make(root, new Vector2(0, -30), 22, "", 0, 0, .3f); small = PenText.Make(root, new Vector2(0, -96), 16, "", 0, 0, .3f); best.enabled = small.enabled = false;
            zone = PenText.Make(root, new Vector2(0, 132), 20, "", 0, 0, .34f); zone.enabled = false;
        }
        public bool Visible { set => root.gameObject.SetActive(value); }
        /// in the main menu only the number is there
        public bool Menu { set { if (value) { menuCount = 10; timeUp = 0; } else menuCount = -1; } }
        /// a new life begins: the heart is inked in, the count is written, and the clock is dark for a moment so it is read at once
        public void ShowHearts() { heartsT = 0; breakT = 9; startT = 0; }
        public void Break(int heartsLeft) { breakT = 0; livesPunch = 1; }
        public void Plus() { plusT = 0; }
        /// a line gave a heart: +1 beside the heart, and the heart is drawn again
        public void Gain() { gainT = 0; heartsT = 0; livesPunch = 1; }
        public void Tick() { punch = 1; }
        /// the name of a zone between two thin lines, for a moment
        public void Zone(string name) { zone.Text = name; zoneT = 0; }
        public void Big(string number, string line, string line2, Color? c, float up = 60) { big.rt.anchoredPosition = new Vector2(0, up); best.rectTransform.anchoredPosition = new Vector2(0, up - 62); small.rectTransform.anchoredPosition = new Vector2(0, up - 120); big.Set(number, "h", c); big.Alpha = 1; bigT = 0; best.Text = line; small.Text = line2; best.enabled = true; small.enabled = line2.Length > 0; }
        public void HideBig() { big.Set(""); best.enabled = small.enabled = false; }

        void Number(string t, bool hot, float alpha, float scale, Vector2 shake, float left)
        {
            string key = (hot ? "h" : "d") + t;
            if (key != shown)
            {
                shown = key; float wd = 0; const float gap = 26;
                for (int i = 0; i < 2; i++) { bool on = i < t.Length; digit[i].enabled = on; if (!on) { LineBoil.Remove(digit[i]); continue; } string n = key.Substring(0, 1) + t[i]; LineBoil.Add(digit[i], n); wd += Art.Step(n + "_0") + gap; }
                float x = -(wd - gap) / 2;
                for (int i = 0; i < t.Length && i < 2; i++) { digit[i].transform.localPosition = new Vector3(x / 32f, -ClockH / 2 / 32f, 0); x += Art.Step(key.Substring(0, 1) + t[i] + "_0") + gap; }
            }
            for (int i = 0; i < 2; i++) { digit[i].sharedMaterial = hot ? Art.Ink : Art.Paint; Color c = hot ? InkSplash.Red : Color.white; c.a = alpha; digit[i].color = c; }
            float zc = 1 / Game.I.Zoom;      // the clock hangs on the camera: when the picture goes close on him, the number must not grow with it
            clock.localScale = Vector3.one * scale * Mathf.Lerp(1, MenuBig, menuK) * zc; clock.localPosition = new Vector3(shake.x / 32f * zc, (640 - Mathf.Lerp(ClockY, MenuY, menuK) + shake.y) / 32f * zc, 10);
            // the small line under the number: how much of ten seconds is left
            bar.enabled = t.Length > 0; float len = BarLong * Mathf.Clamp01(left); bar.transform.localScale = new Vector3(len / 240f, hot ? 1.6f : 1.2f, 1); bar.transform.localPosition = new Vector3(-len / 2 / 32f, -(ClockH / 2 + 30) / 32f, 0);
            bar.sharedMaterial = hot ? Art.Ink : Art.Paint; { Color c = hot ? InkSplash.Red : Color.white; c.a = Mathf.Max(alpha, .5f) * (menuCount >= 0 ? menuFade : 1); bar.color = c; }
        }

        void Update()
        {
            if (w == null) return; float dt = Clock.Dt; bool menu = menuCount >= 0;
            { bool show = !Game.I.Touring; if (play.gameObject.activeSelf != show) play.gameObject.SetActive(show); if (pause.gameObject.activeSelf == menu) pause.gameObject.SetActive(!menu); }      // in the menu the heart is there too (practice), the pause button is not      // heart, best and pause come when the trip up the shaft is over, so they are drawn once
            { bool named = !menu && Game.I.screen != Game.Screen.Menu; nameA = Mathf.MoveTowards(nameA, named ? 1 : 0, dt / .5f); float y = NameY - (Game.I.ViewY - World.StartCam) * 4; title.enabled = nameA > .01f && y > -900; title.rectTransform.anchoredPosition = new Vector2(0, y); title.Alpha = nameA * .55f; title.Show = Mathf.Clamp01(nameT / .6f); nameT = named ? nameT + dt : 0; } float seconds = menu ? menuCount : w.clock;
            int n = Mathf.Max(0, Mathf.CeilToInt(seconds)); bool hot = n <= 3 && (n >= 1 || menu);
            punch = Mathf.MoveTowards(punch, 0, dt / .18f); menuK = Mathf.MoveTowards(menuK, menu ? 1 : 0, dt / .4f); startT += dt;
            float want = menu ? (w.phase == Phase.Ready ? 1 : .36f) : Game.I.Touring ? .1f : Mathf.Lerp(Fresh, Pale, Mathf.SmoothStep(0, 1, (startT - 1.2f) / 1.8f)); strength = Mathf.MoveTowards(strength, want, dt * 2.4f);
            bool on = menu || w.phase != Phase.Dropping && w.phase != Phase.Won;
            Vector2 sh = timeUp > 0 ? Random.insideUnitCircle * 7 * timeUp : Vector2.zero;
            Number(on ? n.ToString() : "", hot, (hot ? 1 : strength) * (menu ? menuFade : 1), 1 + punch * .06f + timeUp * .13f, sh, seconds / 10f);      // quiet again: Khaled found the growing, shaking number annoying

            // lives: one inked heart and a count. It stays
            heartsT += dt; livesPunch = Mathf.MoveTowards(livesPunch, 0, dt / .3f);
            float beat = Mathf.Repeat(Clock.Now * (w.hearts <= 1 ? 2.2f : 1.1f), 1), thump = Mathf.Max(0, 1 - beat / .16f) + .5f * Mathf.Max(0, 1 - Mathf.Abs(beat - .26f) / .1f);      // it beats, faster on the last heart
            heart.fillAmount = Mathf.Clamp01(heartsT / .28f); heart.enabled = w.hearts > 0 || breakT < 1; if (w.hearts != shownLives && breakT > .15f) { shownLives = w.hearts; lives.Text = Mathf.Max(0, w.hearts).ToString(); }
            heart.rectTransform.localScale = Vector3.one * (1 + (heartsT > .3f ? thump * .1f : 0) + livesPunch * .25f); heart.rectTransform.localRotation = Quaternion.Euler(0, 0, heartsT < .28f ? Mathf.Sin(heartsT * 60) * 5 : 0);
            lives.Show = Mathf.Clamp01((heartsT - .22f) / .18f); lives.rectTransform.localScale = Vector3.one * (1 + livesPunch * .35f);
            gainT += dt; gain.enabled = gainT < .9f; if (gainT < .9f) { float k = Mathf.Clamp01(gainT / .6f), e = 1 - Mathf.Pow(1 - k, 3); gain.rectTransform.anchoredPosition = Heart0 + new Vector2(w.hearts > 9 ? 88 : 66, -16 + e * 20); Color c = InkSplash.Red; c.a = Mathf.Clamp01(gainT / .08f) * Mathf.Clamp01((.9f - gainT) / .3f); gain.color = c; }
            // top middle: the best height in metres, only the number. It goes up while he climbs past it
            { int m = Mathf.FloorToInt(Mathf.Max(SaveData.bestPart * w.level.TotalHeight, w.highest) / Chalk.Metre + .001f); if (m != topShown) { if (topShown >= 0 && m > topShown) topPunch = 1; topShown = m; top.Text = m > 0 ? m.ToString() : ""; } topPunch = Mathf.MoveTowards(topPunch, 0, dt / .3f); top.rectTransform.localScale = Vector3.one * (1 + topPunch * .4f); top.Alpha = Game.I.Gliding || menu ? 0 : .85f; }
            skipA = Mathf.MoveTowards(skipA, Game.I.CanSkip ? .7f : 0, dt * 4); skip.Alpha = skipA;
            breakT += dt; bool br = breakT < 1; halfL.enabled = halfR.enabled = br;
            if (br) { Vector2 h = Heart0; float k = Mathf.Max(0, breakT - .15f); Color c = InkSplash.Red; c.a = Mathf.Clamp01((1 - breakT) * 3); halfL.color = halfR.color = c; halfL.rectTransform.anchoredPosition = h + new Vector2(-1 - k * 26, 30 * k - k * k * 300); halfR.rectTransform.anchoredPosition = h + new Vector2(1 + k * 28, 40 * k - k * k * 300); halfL.rectTransform.localRotation = Quaternion.Euler(0, 0, k * 70); halfR.rectTransform.localRotation = Quaternion.Euler(0, 0, -k * 80); halfL.rectTransform.localScale = halfR.rectTransform.localScale = Vector3.one * 1.5f; }

            plusT += dt; plus.enabled = plusT < .7f;
            if (plusT < .7f) { float k = Mathf.Clamp01(plusT / .6f), e = 1 - Mathf.Pow(1 - k, 3); plus.rectTransform.anchoredPosition = new Vector2(menu ? 262 : 205, 640 - (menu ? MenuY : ClockY) - 40 + e * 24); plus.Alpha = Mathf.Clamp01(plusT / .08f) * Mathf.Clamp01((.7f - plusT) / .25f); }
            bigT += dt; { float k = Mathf.Clamp01(bigT / .28f), e = 1 - Mathf.Pow(1 - k, 3); big.rt.localScale = Vector3.one * .5f; big.Alpha = e; best.Alpha = small.Alpha = Mathf.Clamp01((bigT - .12f) / .28f); }
            zoneT += dt; bool z = zoneT < 1.7f; zone.enabled = z;
            if (z) { float a = Mathf.Clamp01(zoneT / .28f) * Mathf.Clamp01((1.7f - zoneT) / .3f); zone.Alpha = a; zone.Show = Mathf.Clamp01(zoneT / .3f); }
        }
    }
}
