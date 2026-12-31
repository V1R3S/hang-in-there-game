using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Slap.Tests
{
    /// The rules of docs/game-design.md, checked with numbers.
    public class RuleTests
    {
        const string Air = "|....................|\n", Floor = "|--------------------|\n";
        static string Rows(string row, int n) => string.Concat(Enumerable.Repeat(row, n));

        /// A tall empty shaft per section, with a wall block in the middle when asked for.
        static World Shaft(string middle1 = null, string middle2 = null, string rain = "", int section = 1)
        {
            string s1 = Rows(Air, 38), s2 = Rows(Air, 48), s3 = Rows(Air, 48);
            if (middle1 != null) s1 = middle1;
            if (middle2 != null) s2 = middle2;
            // start platforms sit in the row right under their line
            string t = rain + "@goal\n" + s3 + "@line 3\n|--------............|\n" + s2 + "@line 2\n|--------............|\n" + s1 + "@line 1\n" + Rows(Floor, 10);
            var w = new World(Level.Parse(t), new TuningData());
            w.StartAt(section);
            w.events.Clear();
            return w;
        }

        static void Run(World w, float seconds) { for (int i = 0; i < seconds / World.Dt - 0.5f; i++) w.Step(); }
        static bool Saw(World w, Ev e) => w.events.Any(x => x.type == e);
        static void Start(World w) { w.Press(w.time, 90, 160); w.Release(w.time, 90, 160); w.Step(); }

        /// Block with its left side at x = 88 and its top 200 u above the floor.
        static World WallAhead() => Shaft(Rows(Air, 13) + Rows("|..........====......|\n", 22) + Rows(Air, 3));

        /// Throw at the wall and press "early" seconds before the touch (negative = after it).
        static World ThrowAtWall(float early, out float touch)
        {
            World w = WallAhead(); w.x = 30; Bot.Throw(w, 60, 0.9f, 0); w.Step();
            World probe = w.Clone(); probe.quiet = false; touch = 0;
            while (!Saw(probe, Ev.Bounce)) { probe.Step(); touch += World.Dt; Assert.Less(touch, 1f, "never touched"); }
            double at = w.time + touch - World.Dt * 0.5 - early;
            while (w.time < at) w.Step();
            w.Press(w.time, 90, 160);
            return w;
        }

        [Test] public void FullThrowIsAbout89High()
        {
            World w = Shaft(); Bot.Throw(w, 90, 1, 0); Run(w, 0.7f);
            Assert.AreEqual(89, w.highest, 1.5f);
        }

        [Test] public void PerfectBonusIsAbout117High()
        {
            World w = Shaft(); w.perfectReady = true; Bot.Throw(w, 90, 1, 0); Run(w, 0.8f);
            Assert.AreEqual(117.5f, w.highest, 1.5f);
        }

        [Test] public void ShortDragCancels()
        {
            World w = Shaft(); w.Press(0, 90, 160); w.Move(0, 90, 155); w.Release(0, 90, 155); Run(w, 0.2f);
            Assert.AreEqual(Hero.Standing, w.hero); Assert.AreEqual(0, w.y);
        }

        [Test] public void NeverThrowsDown()
        {
            World w = Shaft(); w.Press(0, 90, 160); w.Move(0, 60, 220); w.Step();   // drag up-left = aim down-right
            Assert.IsTrue(w.Aim(out float dx, out float dy, out _, out _));
            Assert.Greater(dx, 0); Assert.AreEqual(System.Math.Sin(15 * System.Math.PI / 180), dy, 0.001);
        }

        [Test] public void ThrowMovesInTheSameStep()
        {
            World w = Shaft(); Bot.Throw(w, 90, 1, 0); w.Step();
            Assert.Greater(w.y, 1f);
        }

        [TestCase(0.14f, true, false)] [TestCase(0.08f, true, false)] [TestCase(0.03f, true, true)] [TestCase(0f, true, true)]
        [TestCase(-0.03f, true, true)] [TestCase(-0.10f, true, false)] [TestCase(-0.25f, true, false)] [TestCase(0.23f, true, false)] [TestCase(-0.33f, false, false)]      // since 31 December: 0.22 s early, 0.2 s late
        public void CatchWindows(float early, bool holds, bool perfect)
        {
            World w = ThrowAtWall(early, out _);
            Run(w, 0.2f + System.Math.Max(0, early));
            Assert.AreEqual(holds, w.hero == Hero.Attached, $"{w.hero}");
            Assert.AreEqual(perfect, Saw(w, Ev.PerfectCatch));
            Assert.AreEqual(perfect, w.perfectReady);
        }

        [Test] public void LateCatchSnapsBackToTheTouchPoint()
        {
            World w = ThrowAtWall(-0.1f, out _); w.Step(); w.Step();
            Assert.AreEqual(Hero.Attached, w.hero); Assert.AreEqual(88 - World.HalfW, w.x, 0.01f);
        }

        [Test] public void WrongPressLocksOutForAQuarterSecond()
        {
            World w = Shaft(); Bot.Throw(w, 90, 1, 0); Run(w, 0.05f);
            w.Press(w.time, 90, 160); Run(w, w.T.catchEarly + 0.01f);
            Assert.IsTrue(Saw(w, Ev.Whiff)); Assert.AreEqual(Hero.Slipping, w.hero);
            Run(w, 0.2f); Assert.AreEqual(Hero.Slipping, w.hero);
            Run(w, 0.08f); Assert.AreEqual(Hero.Flying, w.hero);
        }

        [Test] public void HoldingTheFingerFromTheAirAimsOnLanding()
        {
            World w = Shaft(); Bot.Throw(w, 90, 0.3f, 0); Run(w, 0.1f); w.Press(w.time, 50, 50); Run(w, 0.6f);
            Assert.AreEqual(Hero.Standing, w.hero); Assert.IsTrue(w.aiming);
        }

        [Test] public void EdgeCatchPullsHimUp()
        {
            World w = Shaft(Rows(Air, 30) + Rows("|..........====......|\n", 2) + Rows(Air, 6)); w.x = 62;   // top 64 u up
            Bot.Throw(w, 72, 0.9f, 0); w.Step();
            for (int i = 0; i < 200 && w.hero != Hero.Standing; i++) { if (w.CatchPossible() && !w.held) w.Press(w.time, 90, 160); w.Step(); }
            Assert.IsTrue(Saw(w, Ev.EdgeCatch)); Assert.AreEqual(64, w.y, 0.01f);
        }

        [Test] public void SlideIsSlowThenFast()
        {
            World w = ThrowAtWall(0.05f, out _); w.Release(w.time + 0.2, 90, 160); while (w.hero != Hero.Attached) w.Step(); w.y += 90;
            float y0 = w.y; Run(w, 0.5f); Assert.AreEqual(5, y0 - w.y, 0.6f);
            Run(w, 1.0f); float y1 = w.y; Run(w, 0.1f); Assert.AreEqual(4f, y1 - w.y, 0.3f);
        }

        [Test] public void CannotAimIntoTheWall()
        {
            World w = ThrowAtWall(0.05f, out _); while (w.hero != Hero.Attached) w.Step();
            w.Move(w.time, w.anchorX - 30, w.anchorY - 5); w.Step();                 // pull back left = aim right, into the wall
            Assert.IsTrue(w.Aim(out float dx, out _, out _, out _)); Assert.AreEqual(System.Math.Cos(100 * System.Math.PI / 180), dx, 0.001);
        }

        // ---- spikes
        static World OnSpikeBlock()
        {
            World w = Shaft(Rows(Air, 34) + Rows("|......=======.......|\n", 2) + Rows(Air, 2)); w.x = 20;
            Bot.Throw(w, 62, 0.6f, 0); for (int i = 0; i < 100 && !Saw(w, Ev.Land); i++) w.Step(); Assert.AreEqual(Hero.Standing, w.hero); Assert.AreEqual(32, w.y, 0.01f); w.events.Clear(); return w;
        }
        [Test] public void SpikeKillsWhenItsTimeIsOver()
        {
            World w = OnSpikeBlock(); float t = w.state[w.surface].timer, warn = w.T.spikeWarn, all = w.T.spikeTime;
            Run(w, warn - t - 0.05f); Assert.IsFalse(Saw(w, Ev.SpikeWarn)); Run(w, 0.1f); Assert.IsTrue(Saw(w, Ev.SpikeWarn));
            Run(w, all - warn - 0.1f); Assert.AreEqual(Phase.Playing, w.phase); Run(w, 0.1f); Assert.AreEqual(Cause.Spike, w.cause); Assert.AreEqual(Phase.Dying, w.phase);
        }
        [Test] public void SpikesComeAfterTwoAndAHalfSeconds() { var t = GameAssets.It.tuning.data; Assert.AreEqual(2.5f, t.spikeTime, 0.001f); Assert.AreEqual(1.6f, t.spikeWarn, 0.001f); }
        [Test] public void SpikeTimerRunsBackDown()
        {
            World w = OnSpikeBlock(); int box = w.surface; Run(w, 1f); float t = w.state[box].timer;
            Bot.Throw(w, 90, 0.6f, 0); Run(w, 0.3f); Assert.AreEqual(t - 0.3f, w.state[box].timer, 0.03f);
        }
        [Test] public void StartPlatformHasNoSpikeBeforeTheFirstThrow()
        {
            World w = Shaft(); Start(w); Run(w, 5f); Assert.AreEqual(Phase.Playing, w.phase);
        }

        // ---- bombs
        static World OnBomb()
        {
            World w = Shaft(null, Rows(Air, 44) + Rows("|.........BBBBBB.....|\n", 2) + Rows(Air, 1), "", 2);
            w.x = 40; Bot.Throw(w, 62, 0.6f, 0); for (int i = 0; i < 200 && !Saw(w, Ev.FuseLit); i++) w.Step();
            Assert.AreEqual(Hero.Standing, w.hero); return w;
        }
        [Test] public void BombKillsAfterTheFuse()
        {
            World w = OnBomb(); Run(w, w.T.fuse - 0.05f); Assert.AreEqual(Phase.Playing, w.phase); Run(w, 0.1f); Assert.AreEqual(Cause.Bomb, w.cause);
            Assert.AreEqual(3, w.events.Count(e => e.type == Ev.BombBeep));
        }
        [Test] public void LeavingLateIsABlast()
        {
            World w = OnBomb(); float y = w.y; Run(w, w.T.fuse - 0.25f); Bot.Throw(w, 90, 0.3f, 0); Run(w, 0.7f);
            Assert.IsTrue(Saw(w, Ev.BlastThrow)); Assert.AreEqual(174, w.highest - y, 3f); Assert.AreNotEqual(Phase.Dying, w.phase);
        }
        [Test] public void LeavingEarlyIsNormalAndTheBombComesBack()
        {
            World w = OnBomb(); int b = w.surface; Run(w, 0.5f); w.x = w.level.boxes[b].x0; Bot.Throw(w, 160, 0.9f, 0); Run(w, 0.1f);
            Assert.IsFalse(Saw(w, Ev.BlastThrow)); Run(w, w.T.fuse - 0.55f); Assert.IsTrue(Saw(w, Ev.BombBoom)); Assert.Greater(w.state[b].gone, 0);
            Assert.AreNotEqual(Cause.Bomb, w.cause);
        }

        // ---- fire and rocks
        [Test] public void FireKillsAndIsAnnounced()
        {
            World w = Shaft(null, null, "@fire 1 4\n", 3); w.x = 36; Start(w); Run(w, 0.5f); Assert.IsTrue(w.Marker(0, out float x, out _)); Assert.AreEqual(36, x);
            Run(w, 3.5f); Assert.AreEqual(Cause.Fire, w.cause);
        }
        [Test] public void RocksCarryHimAndCrumble()
        {
            World w = Shaft(null, null, "@rock 0.2 12\n", 3); w.x = 68; Start(w);
            for (int i = 0; i < 900 && !(w.rocks[0].alive && w.rocks[0].y < w.y + 50); i++) w.Step();
            Bot.Throw(w, 75, 0.6f, 0); for (int i = 0; i < 100 && w.surface < World.RockBase; i++) w.Step();
            Assert.GreaterOrEqual(w.surface, World.RockBase, "did not land on the rock"); Assert.AreEqual(Phase.Playing, w.phase);
            Run(w, 0.4f); Assert.AreEqual(w.rocks[0].y, w.y, 0.5f); w.events.Clear(); Run(w, 1.2f); Assert.IsTrue(Saw(w, Ev.RockBreak));
        }

        // ---- clock, lives, coming back (table in section 5.2)
        [Test] public void ClockWaitsForTheFirstPress() { World w = Shaft(); Run(w, 2); Assert.AreEqual(10, w.clock); Start(w); Run(w, 1); Assert.AreEqual(9, w.clock, 0.03f); }
        [Test] public void ClockDeathGoesToTheSectionStart()
        {
            World w = Shaft(null, null, "", 2); Start(w); Run(w, 10.02f); Assert.AreEqual(Cause.Clock, w.cause); Run(w, 0.8f);
            Assert.AreEqual(Phase.Ready, w.phase); Assert.AreEqual(10, w.clock); Assert.AreEqual(w.T.hearts - 1, w.hearts); Assert.AreEqual(w.level.lineY[2], w.y);
        }
        [Test] public void OtherDeathKeepsTheClockButAtLeastFive()
        {
            World w = OnSpikeBlock(); w.clock = 8; w.Die(Cause.Spike); Run(w, 0.8f); Assert.AreEqual(8, w.clock, 0.02f); Assert.AreEqual(32, w.y);
            Start(w); w.clock = 1; w.Die(Cause.Fall); Run(w, 0.8f); Assert.AreEqual(5, w.clock, "on a ledge inside the stage: at least 5"); Assert.AreEqual(10, new TuningData().hearts);
        }
        [Test] public void BackOnTheLineGivesAtLeastTen()
        {
            World w = Shaft(null, null, "", 2); Start(w); w.clock = 3; w.Die(Cause.Fall); Run(w, 0.8f); Assert.AreEqual(w.level.lineY[2], w.y); Assert.AreEqual(10, w.clock, "on the line: at least 10");
            Start(w); w.clock = 14; w.Die(Cause.Fall); Run(w, 0.8f); Assert.AreEqual(14, w.clock, 0.02f, "more than 10 is kept");
        }
        [Test] public void LastHeartStartsOver()
        {
            World w = Shaft(null, null, "", 3); w.hearts = 1; Start(w); w.Die(Cause.Fire); Run(w, 0.8f); Assert.AreEqual(Phase.Dropping, w.phase);
            Run(w, 1.25f); Assert.AreEqual(Phase.Ready, w.phase); Assert.AreEqual(1, w.section); Assert.AreEqual(w.T.hearts, w.hearts); Assert.AreEqual(10, w.clock);
        }
        [Test] public void RespawnTakesAtMost08Seconds() => Assert.LessOrEqual(new TuningData().respawnTime, 0.8f);
        [Test] public void FallingOutOfTheScreenKills()
        {
            World w = Shaft(null, null, "", 2); w.x = 140; w.hero = Hero.Flying; w.surface = -1; Start(w); float top = w.camHigh; Run(w, 0.3f); Assert.AreEqual(Phase.Playing, w.phase, "above the red line he lives");
            Assert.Greater(w.T.deadRoom, 40f, "the dead line lies under the picture, so a fall can still be saved");
            for (int i = 0; i < 360 && w.phase == Phase.Playing; i++) w.Step();
            Assert.AreEqual(Cause.Fall, w.cause); Assert.Less(w.y + World.BodyH / 2, top - w.T.deadRoom + 4, "he is lost when his middle is deadRoom under the old lower edge"); Assert.Less(w.camY, top - 5, "the picture went down with him"); Assert.GreaterOrEqual(w.camY, top - w.T.fallRoom - w.T.deadRoom - 0.01f);
        }
        [Test] public void CrossingAddsTenAndWinsOverDying()
        {
            World w = Shaft(); Start(w); w.y = 318; w.x = 120; w.hero = Hero.Flying; w.surface = -1; w.vy = 200; w.clock = World.Dt * 0.5f; w.Step();
            Assert.AreEqual(2, w.section); Assert.AreEqual(Phase.Playing, w.phase); Assert.AreEqual(10, w.clock, 0.05f);
        }
        [Test] public void LinesInsideAZoneGiveTenSecondsAndKeepThePen()
        {
            var w = new World(Level.Parse("@goal\n" + Rows(Air, 20) + "@line\n|--------............|\n" + Rows(Air, 20) + "@line 2\n|--------............|\n" + Rows(Air, 20) + "@line\n|--------............|\n" + Rows(Air, 20) + "@line 1\n" + Rows(Floor, 4)), new TuningData());
            Assert.AreEqual(4, w.level.stages); Assert.AreEqual(1, w.level.zone[2]); Assert.AreEqual(2, w.level.zone[3]); Assert.AreEqual(2, w.level.zone[4]);
            w.events.Clear(); Start(w); w.clock = 3; w.y = w.level.lineY[2] - 9; w.x = 120; w.hero = Hero.Flying; w.surface = -1; w.vy = 200; Run(w, 0.05f);
            Assert.AreEqual(2, w.stage); Assert.AreEqual(1, w.section); Assert.AreEqual(13, w.clock, 0.1f); Assert.AreEqual(0, w.events.First(e => e.type == Ev.LineCrossed).value);
            w.events.Clear(); w.y = w.level.lineY[3] - 9; w.vy = 200; Run(w, 0.05f);
            Assert.AreEqual(3, w.stage); Assert.AreEqual(2, w.section); Assert.AreEqual(2, w.events.First(e => e.type == Ev.LineCrossed).value);
            w.Die(Cause.Clock); Run(w, 0.8f); Assert.AreEqual(w.level.lineY[3], w.y);         // back to the line he crossed last
        }
        [Test] public void ALedgeOfOneRowIsThin()
        {
            World w = Shaft(Rows(Air, 30) + "|..........====......|\n" + Rows(Air, 7));
            Box b = w.level.boxes.First(x => x.kind == Kind.Block); Assert.AreEqual(Level.Slab, b.H); Assert.AreEqual(64, b.y1);
        }
        [Test] public void PracticeIsARoomOfItsOwn()
        {
            // the practice room has its own clock and its own hearts. Dying there costs a heart and puts him back on the floor; it never ends, and it is never a run
            World w = Shaft(Rows(Air, 34) + "|......=======.......|\n" + Rows(Air, 3)); w.BeginPractice(); w.events.Clear();
            Bot.Throw(w, 60, 0.6f, 0); Run(w, 2f); Assert.IsTrue(Saw(w, Ev.Throw)); Assert.Less(w.clock, 10); Assert.AreEqual(0, w.runTime);
            Run(w, 12f); Assert.AreEqual(Phase.Ready, w.phase); Assert.AreEqual(w.T.hearts - 1, w.hearts); Assert.AreEqual(10, w.clock); Assert.AreEqual(World.StartCam, w.camY); Assert.AreEqual(0, w.y); Assert.IsTrue(w.practice);
            w.hearts = 1; Bot.Throw(w, 60, 0.6f, 0); Run(w, 12f); Assert.AreEqual(w.T.hearts, w.hearts, "after the last heart the hearts are full again"); Assert.IsTrue(w.practice); Assert.AreEqual(Phase.Ready, w.phase);
            Bot.Throw(w, 90, 1f, 0); Run(w, 0.5f); Assert.LessOrEqual(w.y + World.BodyH, World.PracticeTop + 3f, "he cannot leave the screen");
            w.NewRun(); Assert.IsFalse(w.practice); Assert.IsTrue(w.state.All(s => s.gone <= 0), "a real run has every block again"); Assert.AreEqual(0f, w.highest);
        }
        [Test] public void GoalWins()
        {
            World w = Shaft(null, null, "", 3); Start(w); w.y = w.level.lineY[4] - 14; w.x = 120; w.hero = Hero.Flying; w.surface = -1; w.vy = 200; Run(w, 0.05f);
            Assert.AreEqual(Phase.Won, w.phase);
        }

        // ---- the last list of 30 December
        [Test] public void EveryLineGivesOneHeart()
        {
            World w = Shaft(null, null, "", 1); Start(w); int before = w.hearts; w.y = w.level.lineY[2] - 14; w.x = 120; w.hero = Hero.Flying; w.surface = -1; w.vy = 200; Run(w, 0.05f);
            Assert.AreEqual(2, w.stage); Assert.AreEqual(before + 1, w.hearts);
        }
        [Test] public void OuterWallIsSlipperyAndThrowsWeakly()
        {
            World w = Shaft(Rows(Air, 38)); Start(w); w.x = 150; w.y = 120; w.hero = Hero.Flying; w.surface = -1; w.vx = 200; w.vy = 0; w.Press(w.time, 90, 160);
            for (int i = 0; i < 60 && w.hero != Hero.Attached; i++) w.Step();
            Assert.AreEqual(Hero.Attached, w.hero, "he can still hold an outer wall"); Assert.IsTrue(w.OnOuterWall); float y0 = w.y; w.Release(w.time, 90, 160);
            Run(w, 0.25f); Assert.Less(w.y, y0 - 0.2f * w.T.wallSlide, "he slides fast at once");
            w.Press(w.time, 90, 160); w.Move(w.time, 130, 120); w.Step(); Assert.IsTrue(w.Aim(out _, out _, out float speed, out float power)); Assert.AreEqual(1f, power, 0.01f);
            Assert.AreEqual(w.T.throwFull * w.T.wallThrow, speed, 1f);
        }
        [Test] public void TheDeadLineCutsHimInTheMiddle()
        {
            World w = Shaft(Rows(Air, 38)); Start(w); w.x = 90; w.y = w.camHigh + 20; w.hero = Hero.Flying; w.surface = -1; w.vy = -100; float line = w.DeathLine;
            for (int i = 0; i < 600 && w.phase == Phase.Playing; i++) w.Step();
            Assert.AreEqual(Cause.Fall, w.cause); Assert.AreEqual(line, w.y + World.BodyH / 2, 3f, "his middle is at the line");
        }

        // ---- the real level
        [Test] public void BotClimbsEveryLineWithNormalThrows([Values(1, 2, 3, 4, 5, 6, 7, 8, 9, 10)] int s)
        {
            var g = GameAssets.It; var w = new World(Level.Parse(g.level.text), g.tuning.data.Copy()); if (s > w.level.stages) Assert.Pass("the level has fewer lines"); w.StartAt(s);
            var bot = new Bot(); var path = bot.Solve(w, w.level.lineY[s + 1], out Node end);
            Assert.IsNotNull(path, bot.trouble); Assert.Less(end.t, 9f); TestContext.WriteLine($"{path.Count} throws, {end.t:0.0} s");
        }
    }
}
