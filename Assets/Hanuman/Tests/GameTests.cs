using System;
using System.Collections.Generic;
using System.Linq;
using Hanuman.Core;
using NUnit.Framework;

namespace Hanuman.Tests
{
    public class ContentTests
    {
        [Test] public void AllContentIsValid() { var bad = ContentCheck.Run(TestContent.Load()); Assert.That(bad, Is.Empty, string.Join("\n", bad)); }

        [Test] public void MistakesAreReported()
        {
            var db = TestContent.Load(); db.Foes["wolf"] = new FoeData { id = "wolf", sheet = "no_such_sheet", behaviour = "sleeper" }; var l = db.Levels.Values.First(); l.entities.Add(new EntityData { type = "teapot", x = 5, y = 5 });
            string all = string.Join("\n", ContentCheck.Run(db)); Assert.That(all, Does.Contain("no_such_sheet")); Assert.That(all, Does.Contain("sleeper")); Assert.That(all, Does.Contain("teapot"));
        }
        [Test] public void EveryStageDraws()
        {
            var db = TestContent.Load(); var g = new GameFlow(db); var f = new Frame(db); for (int c = 0; c < db.Chapters.Count; c++) for (int s = 0; s < db.Chapters[c].stages.Count; s++) { g.GoTo(c, s); for (int i = 0; i < 90; i++) g.Step(default); g.Draw(f); Assert.That(f.Sprites, Is.Not.Empty, db.Chapters[c].stages[s].type); }
        }
    }

    public class ArtToolTests
    {
        [Test] public void GridSheetsNeedNoJson()
        {
            var s = ArtTools.Grid("wolf@64x48", 256, 96, (c, r) => r == 0 || c < 2); Assert.That(s.name, Is.EqualTo("wolf")); Assert.That(s.Clip("walk").frames.Count, Is.EqualTo(4)); Assert.That(s.Clip("attack").frames.Count, Is.EqualTo(2));
            var f = s.At("attack", 0); Assert.That((f.x, f.y, f.ox, f.oy), Is.EqualTo((0, 48, 32, 48))); Assert.Throws<ContentException>(() => ArtTools.Grid("wolf@big", 64, 64));
        }
        [Test] public void NormalMapFacesOutwards()
        {
            const int n = 16; var p = new byte[n * n * 4]; for (int y = 3; y < 13; y++) for (int x = 3; x < 13; x++) { int i = (y * n + x) * 4; p[i] = p[i + 1] = p[i + 2] = 200; p[i + 3] = 255; }
            var o = ArtTools.NormalMap(p, n, n); int At(int x, int y, int c) => o[(y * n + x) * 4 + c]; Assert.That(At(3, 8, 0), Is.LessThan(110)); Assert.That(At(12, 8, 0), Is.GreaterThan(146)); Assert.That(At(8, 3, 1), Is.LessThan(110)); Assert.That(At(8, 12, 1), Is.GreaterThan(146)); Assert.That(At(0, 0, 3), Is.EqualTo(0));
        }
    }

    public class PlayTests
    {
        static ContentDb Flat(string foe = null, float foeX = 12)
        {
            var db = TestContent.Load(); var l = new LevelData { id = "flat", spawnX = 5, spawnY = 14 }; for (int y = 0; y < 18; y++) l.tiles.Add(new string(y < 15 ? ' ' : '#', 40)); if (foe != null) l.entities.Add(new EntityData { type = foe, x = foeX, y = 14 });
            db.Levels["flat"] = l; db.Chapters.Clear(); db.Chapters.Add(new ChapterData { id = "t", stages = { new StageData { type = "platform", level = "flat" } } }); return db;
        }
        static void Run(GameFlow g, int steps, Intent i = default) { for (int n = 0; n < steps; n++) g.Step(i); }

        [Test] public void JumpClearsTwoTilesButNotThree()
        {
            var g = new GameFlow(Flat()); var w = (PlatformStage)g.Stage; float floor = w.Hero.Y, top = floor; g.Step(new Intent { Jump = true, JumpHeld = true }); for (int i = 0; i < 60; i++) { g.Step(new Intent { JumpHeld = true }); top = Math.Min(top, w.Hero.Y); }
            Assert.That(floor - top, Is.InRange(66, 90)); Assert.That(w.Hero.Y, Is.EqualTo(floor));
        }
        [Test] public void RunsAtTheSpeedInTheFile() { var g = new GameFlow(Flat()); var w = (PlatformStage)g.Stage; Run(g, 30, new Intent { X = 1 }); float x = w.Hero.X; Run(g, 60, new Intent { X = 1 }); Assert.That(w.Hero.X - x, Is.EqualTo(g.G.Content.Hero.runSpeed).Within(2)); }
        [Test] public void EveryBehaviourRunsFromAFileAlone([ValueSource(nameof(Behaviours))] string behaviour)
        {
            var db = Flat(); db.Foes["probe"] = new FoeData { id = "probe", sheet = "boar", behaviour = behaviour }; db.Levels["flat"].entities.Add(new EntityData { type = "probe", x = 12, y = 14 });
            var g = new GameFlow(db); var foe = ((PlatformStage)g.Stage).Entities.OfType<Foe>().Single(); float x = foe.X, y = foe.Y; bool moved = false; for (int i = 0; i < 600; i++) { g.Step(default); moved |= Math.Abs(foe.X - x) + Math.Abs(foe.Y - y) > 3; } Assert.That(moved);
        }
        static IEnumerable<string> Behaviours => Registry.Behaviours.All;
        [Test] public void StonesDefeatABoar() { var g = new GameFlow(Flat("boar", 10)); var w = (PlatformStage)g.Stage; for (int i = 0; i < 240; i++) g.Step(new Intent { Action = i % 25 == 0 }); Assert.That(w.Entities.OfType<Foe>(), Is.Empty); Assert.That(g.G.Gems, Is.GreaterThan(0)); }
        [Test] public void RunningOutOfStrengthRestsAndReturns() { var g = new GameFlow(Flat()); g.G.Strength = 0; g.Step(default); Assert.That(g.Resting); Run(g, 180); Assert.That(g.Resting, Is.False); Assert.That(g.G.Strength, Is.EqualTo(g.G.Content.Hero.strength)); }

        [Test] public void TheWholeFirstChapterCanBeFinished([Values(1, 2, 3)] int seed)
        {
            var g = new GameFlow(TestContent.Load(), seed); var robot = new Robot(Robot.SumeruShrine); int last = g.G.Content.Chapters[0].stages.Count - 1;
            for (int i = 0; i < 60 * 420 && !(g.Chapter == 0 && g.Index == last); i++) { g.Step(robot.Think(g)); Assert.That(robot.Stuck, Is.LessThan(60 * 30), $"stuck on the way to stop {robot.Next}"); }
            Assert.That(g.Index, Is.EqualTo(last), "never reached the end");
        }
    }
}
