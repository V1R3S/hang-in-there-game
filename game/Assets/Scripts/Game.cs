using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slap
{
    /// The game loop: reads the finger, plays the simulation forward, tells everybody what happened, and knows which screen is open.
    public class Game : MonoBehaviour
    {
        public enum Screen { Menu, Play, Pause }
        public static Game I { get; private set; }
        public World world; public TuningData T; public Camera cam; public Transform canvas;
        public float speed = 1f;                 // 0 = frozen
        public float left;                       // part of a step that is not played yet
        public Screen screen = Screen.Menu;
        public Effects fx; public Hud hud; public Menus menus; public Hints hints; public Chalk chalk; public Cards cards; public Ghost ghost; public LevelView level; public HeroView hero; InkSplash ink; MusicSequencer music; Director director;
        public bool ShowHero => true;
        public bool Gliding => gliding;
        public float IdleTime { get; private set; }

        readonly float[] buffer = new float[64 * 4]; double rest; float viewY, freeze, slow; bool gliding, tour, worldFinger; float glideFrom, glideT, tourTop, tourDown, baseSize, zoomK; Vector2 zoomAt;
        const float TourUp = 7f, TourHold = .4f, TourDown = .7f, ZoomIn = .38f; const int TourSeen = 6;
        /// 1 = normal. More while the picture is close on him after a death
        public float Zoom { get; private set; } = 1;
        public static bool NoTour;               // the capture tool films without the trip, unless it asks for it
        public bool Touring => gliding && tour;
        public bool CanSkip => Touring && SaveData.Seen(TourSeen) && glideT < TourUp + TourHold;
        public World.InputTap tap;               // the capture tool and the bot listen here

        void Awake()
        {
            I = this; Application.targetFrameRate = -1; cam = Camera.main; baseSize = cam.orthographicSize; GameAssets a = GameAssets.It; T = a.tuning.data.Copy(); SaveData.Load(); LineBoil.Clear(); Art.Load(a);
            world = new World(Level.Parse(a.level.text), T); world.events.Clear();
            canvas = MakeCanvas(); gameObject.AddComponent<LineBoil>(); gameObject.AddComponent<Sfx>(); music = gameObject.AddComponent<MusicSequencer>(); ink = gameObject.AddComponent<InkSplash>();
            fx = new GameObject("Effects").AddComponent<Effects>(); level = new GameObject("Level").AddComponent<LevelView>(); level.Build(world); hero = new GameObject("Hero").AddComponent<HeroView>(); hero.Build(world); chalk = new GameObject("Chalk").AddComponent<Chalk>(); chalk.Build(world); ghost = new GameObject("Ghost").AddComponent<Ghost>(); ghost.Build(world);
            hud = gameObject.AddComponent<Hud>(); hud.Build(world, canvas); menus = gameObject.AddComponent<Menus>(); menus.Build(canvas); hints = gameObject.AddComponent<Hints>(); hints.Build(canvas); cards = gameObject.AddComponent<Cards>(); cards.Build(canvas); director = new Director(this);
            Web.Init(); viewY = Menus.CamY; ToMenu();
#if SLAP_TOOLS || UNITY_EDITOR
            gameObject.AddComponent<TestTools>();
#endif
        }

        Transform MakeCanvas()
        {
            var o = new GameObject("Canvas"); var c = o.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 10; c.sortingOrder = 120;
            var s = o.AddComponent<UnityEngine.UI.CanvasScaler>(); s.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(720, 1280); s.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand; return o.transform;
        }

        // ---- screens
        public void ToMenu() { cards?.Close(); director?.SaveBest(); ghost.Keep(); menus.ClosePause(); screen = Screen.Menu; speed = 1; hud.Menu = true; hud.HideBig(); hud.ShowHearts(); world.BeginPractice(); world.events.Clear(); hero.Snap(); director.Reset(); viewY = Menus.CamY; gliding = false; zoomK = 0; ink.Set(1); menus.OpenMain(); }
        /// PLAY: the very first time three cards explain the game, then the run starts
        public void Play() { if (SaveData.Seen(Cards.IntroSeen)) StartRun(); else cards.OpenIntro(StartRun); }
        public void StartRun()
        {
            menus.CloseMain(); ghost.Keep(); world.NewRun(); world.events.Clear(); director.Reset(); hero.Snap(); gliding = true; glideT = 0; glideFrom = viewY; screen = Screen.Play; hud.Menu = false; hud.ShowHearts(); speed = 1;
            // before the run the picture travels up the whole shaft and comes back, so everybody sees how far it goes
            tour = !NoTour; tourTop = world.level.GoalY - World.ScreenH * .55f; tourDown = TourDown;
        }
        void Glided() { gliding = false; if (tour) { tour = false; SaveData.See(TourSeen); ink.Set(1); hud.ShowHearts(); } viewY = world.camY; }
        /// a press during the trip (not the very first time): straight back down
        void SkipTour() { tourTop = viewY; tourDown = .45f; glideT = TourUp + TourHold; }
        public void Pause() { if (screen != Screen.Play || gliding) return; screen = Screen.Pause; director.SaveBest(); world.DropFinger(); speed = 0; menus.OpenPause(); }
        public void Resume() { menus.ClosePause(); screen = Screen.Play; speed = 1; }
        public void Restart() { director.SaveBest(); ghost.Keep(); menus.ClosePause(); screen = Screen.Play; speed = 1; world.NewRun(); world.events.Clear(); director.Reset(); hud.HideBig(); hud.ShowHearts(); hero.Snap(); ink.Set(1); viewY = world.camY; }
        /// the picture goes close to this place for a moment (a death)
        public void ZoomAt(float x, float y) { zoomAt = new Vector2(x, y); }
        public void Freeze(float t) => freeze = Mathf.Max(freeze, t);
        public void Slow(float t) => slow = t;

        void Update()
        {
            bool hidden = Web.WasHidden(); if (hidden) { PenButton.Cancel(); Pause(); }
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) { if (screen == Screen.Pause) Resume(); else Pause(); }
            float real = Mathf.Min(Clock.Dt, .1f), sp = screen == Screen.Play && !gliding || screen == Screen.Menu && !cards.Open ? 1 : 0;      // in the menu the game runs too: it is the place to practise
            if (freeze > 0) { freeze -= real; sp = 0; }
            if (slow > 0) { slow -= real; sp *= .25f; }
            speed = sp; music.mode = screen == Screen.Menu ? MusicSequencer.Mode.Menu : screen == Screen.Pause ? MusicSequencer.Mode.Pause : MusicSequencer.Mode.Game; music.section = world.section; music.clock = world.phase == Phase.Playing || world.phase == Phase.Dying ? world.clock : 10;

            level.reveal = screen == Screen.Menu ? 0 : Mathf.MoveTowards(level.reveal, world.phase == Phase.Dropping ? .22f : 1, real / .4f);
            if (gliding)
            {
                glideT += real; float E(float k) { k = Mathf.Clamp01(k); return .5f * k + .5f * k * k * (3 - 2 * k); }
                if (!tour) { float k = glideT / .3f; viewY = Mathf.Lerp(glideFrom, world.camY, k * k * (3 - 2 * k)); if (k >= 1) Glided(); }
                else
                {
                    if (glideT < TourUp) viewY = Mathf.Lerp(glideFrom, tourTop, E(glideT / TourUp));
                    else if (glideT < TourUp + TourHold) viewY = tourTop;
                    else { float k = (glideT - TourUp - TourHold) / tourDown; viewY = Mathf.Lerp(tourTop, world.camY, Mathf.SmoothStep(0, 1, k)); if (k >= 1) Glided(); }
                    if (gliding) { int z = world.level.StageAt(viewY + World.ScreenH * .45f); if (z != ink.section) ink.Set(z); }      // every stretch is seen with its own pen. No wet splash here: on a moving picture it was an ugly stain (Khaled)
                }
            }
            rest += real * speed; int steps = (int)(rest / World.Dt); double newest = world.time + rest, lastStep = world.time + steps * World.Dt;
            int n = Web.Poll(buffer);
            for (int i = 0; i < n; i++)
            {
                int type = (int)buffer[i * 4]; float fx01 = buffer[i * 4 + 1], fy01 = buffer[i * 4 + 2]; var p = new Vector2((fx01 - .5f) * 720, (fy01 - .5f) * 1280);
                double stamp = newest - buffer[i * 4 + 3] * speed, at = Math.Max(world.time, Math.Min(stamp, lastStep - World.Dt * .5)); Finger(type, p, at, stamp);
            }
            for (int i = 0; i < steps; i++) { tap?.Invoke(world, i); world.Step(); if (world.events.Count > 0) { Tell(); if (freeze > 0) { rest = 0; steps = 0; } } }
            rest = Math.Max(0, rest - steps * World.Dt); if (speed == 0) rest = 0; left = (float)rest;
            IdleTime = world.phase == Phase.Ready && screen == Screen.Play ? IdleTime + real : 0;
            director.Tick(real * speed);
        }

        void Finger(int type, Vector2 p, double at, double stamp)
        {
            float x = p.x / 4 + World.ScreenW / 2, y = p.y / 4 + World.ScreenH / 2;
            if (type == 0)
            {
                worldFinger = false; MusicSequencer.Allowed = true;
                if (PenButton.Down(p)) return;
                if (cards.Open) { cards.Tap(); return; }
                if (screen == Screen.Menu) { menus.TouchMain(p); worldFinger = true; world.Press(at, x, y, stamp); return; }
                if (screen == Screen.Pause) { menus.TouchPause(p); return; }
                if (gliding) { if (CanSkip && glideT > .3f) SkipTour(); return; }
                worldFinger = true; world.Press(at, x, y, stamp);
            }
            else if (type == 1) { if (worldFinger) world.Move(at, x, y); else PenButton.Move(p); }
            else { if (worldFinger) world.Release(at, x, y); else PenButton.Up(p); worldFinger = false; }
        }

        void Tell() { List<Event> e = world.events; for (int i = 0; i < e.Count; i++) { director.On(e[i]); if (screen == Screen.Play) hints.On(e[i].type); } e.Clear(); }

        void LateUpdate()
        {
            if (screen != Screen.Menu && !gliding)
            {
                float want = world.camY, dt = Clock.Dt;
                if (world.phase == Phase.Dying && !world.lastHeart && world.phaseTime > .55f) { want = world.RespawnCam(); viewY = Mathf.Lerp(viewY, want, 1 - Mathf.Exp(-13 * dt * (speed > 0 ? 1 : 0))); }
                else if (world.phase == Phase.Dropping) { want = World.StartCam; viewY = Mathf.Lerp(viewY, want, 1 - Mathf.Exp(-7.5f * dt * speed)); }
                else viewY = Mathf.Abs(want - viewY) < 3 ? want : Mathf.Lerp(viewY, want, 1 - Mathf.Exp(-22 * dt));
            }
            // a death: the picture goes close to him for a moment, then back out while it glides to where he comes back
            bool close = screen != Screen.Menu && world.phase == Phase.Dying && world.phaseTime < .6f;      // with the slow motion of a death this is about one second
            zoomK = Mathf.MoveTowards(zoomK, close ? 1 : 0, Clock.Dt / (close ? .13f : .22f)); float e = zoomK * zoomK * (3 - 2 * zoomK); Zoom = 1 + ZoomIn * e; cam.orthographicSize = baseSize / Zoom;
            float halfW = World.ScreenW / 2, halfH = World.ScreenH / 2, cx = Mathf.Clamp(zoomAt.x, U.Mid - halfW + halfW / Zoom, U.Mid + halfW - halfW / Zoom), cy = Mathf.Clamp(zoomAt.y, viewY + halfH / Zoom, viewY + World.ScreenH - halfH / Zoom);
            Vector3 c = U.Pos(Mathf.Lerp(U.Mid, cx, e), Mathf.Lerp(viewY + halfH, cy, e), -10); Vector2 s = fx.Shake / 32f / Zoom; cam.transform.position = c + new Vector3(s.x, s.y);
        }
        public float ViewY { get => viewY; set => viewY = value; }

        /// Where to draw him: the last step plus the little bit of time after it.
        public Vector2 HeroNow()
        {
            World w = world; if (w.phase == Phase.Playing && (w.hero == Hero.Flying || w.hero == Hero.Slipping)) return new Vector2(w.x + w.vx * left, w.y + w.vy * left); return new Vector2(w.x, w.y);
        }
    }
}
