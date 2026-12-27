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
            var s = ArtTools.Grid("wolf@64x48", 256, 96, (x, y, w, h) => y == 0 || x < 128); Assert.That(s.name, Is.EqualTo("wolf")); Assert.That(s.Clip("walk").frames.Count, Is.EqualTo(4)); Assert.That(s.Clip("attack").frames.Count, Is.EqualTo(2));
            var f = s.At("attack", 0); Assert.That((f.x, f.y, f.ox, f.oy), Is.EqualTo((0, 48, 32, 48))); Assert.Throws<ContentException>(() => ArtTools.Grid("wolf@big", 64, 64)); Assert.That(ArtTools.Grid("wolf@128x96@2", 512, 192).scale, Is.EqualTo(2));
        }
        [Test] public void NormalMapFacesOutwards()
        {
            const int n = 16; var p = new byte[n * n * 4]; for (int y = 3; y < 13; y++) for (int x = 3; x < 13; x++) { int i = (y * n + x) * 4; p[i] = p[i + 1] = p[i + 2] = 200; p[i + 3] = 255; }
            var o = ArtTools.NormalMap(p, n, n); int At(int x, int y, int c) => o[(y * n + x) * 4 + c]; Assert.That(At(3, 8, 0), Is.LessThan(110)); Assert.That(At(12, 8, 0), Is.GreaterThan(146)); Assert.That(At(8, 3, 1), Is.LessThan(110)); Assert.That(At(8, 12, 1), Is.GreaterThan(146)); Assert.That(At(0, 0, 3), Is.EqualTo(0));
        }
    }

    /// <summary>Packs, looks and swaps. Extra files are kept in memory and laid over the real content.</summary>
    public class SwapTests
    {
        static void Swap(TestContent c, string kind, string from, string to) => c.Extra["Config/game.json"] = "{\"swaps\":[{\"kind\":\"" + kind + "\",\"from\":\"" + from + "\",\"to\":\"" + to + "\"}]}";
        static ContentDb With(string kind, string from, string to) { var c = new TestContent(); Swap(c, kind, from, to); return ContentBuilder.Build(c); }

        [Test] public void EveryLookIsComplete()
        {
            var game = TestContent.Load().Game; Assert.That(game.looks.Count, Is.GreaterThan(1));
            foreach (var look in game.looks) { var db = TestContent.Load(look.name); Assert.That(db.Look.name, Is.EqualTo(look.name)); var bad = ContentCheck.Run(db); Assert.That(bad, Is.Empty, string.Join("\n", bad)); var g = new GameFlow(db); var f = new Frame(db); for (int c = 0; c < db.Chapters.Count; c++) for (int s = 0; s < db.Chapters[c].stages.Count; s++) { g.GoTo(c, s); for (int i = 0; i < 90; i++) g.Step(default); g.Draw(f); Assert.That(f.Sprites, Is.Not.Empty); } }
        }
        [Test] public void LooksDifferInArtButNotInSize()
        {
            ContentDb a = TestContent.Load("new"), b = TestContent.Load("classic"); Assert.That(a.Pictures["boar"], Is.Not.EqualTo(b.Pictures["boar"])); Assert.That(a.Sfx["jump"], Is.EqualTo(b.Sfx["jump"]));
            SpriteCmd Draw(ContentDb db) { var f = new Frame(db); f.Sprite("boar", "walk_0", 300, 200); return f.Sprites.Single(); } SpriteCmd p = Draw(a), q = Draw(b); Assert.That((p.X, p.Y, p.W, p.H), Is.EqualTo((q.X, q.Y, q.W, q.H))); Assert.That(p.Image.w, Is.EqualTo(q.Image.w * 2));
        }
        [Test] public void AnythingCanBeSwapped()
        {
            var db = With("sheet", "boar", "vulture"); Assert.That(db.Sheet("boar").name, Is.EqualTo("vulture")); Assert.That(db.Problems, Has.Some.Contains("charge"));
            db = With("sound", "jump", "leap"); Assert.That(db.Sfx["jump"], Is.EqualTo("Audio/Sfx/leap")); Assert.That(With("music", "shrine", "battle").Music["shrine"], Is.EqualTo("Audio/Music/battle"));
            Assert.That(With("enemy", "boar", "vulture").Foes["boar"].id, Is.EqualTo("vulture")); Assert.That(With("backdrop", "sky_dawn", "sky_high").Sheet("@sky_dawn").name, Is.EqualTo("@sky_high"));
        }
        [Test] public void APictureCanComeFromAnotherSheet()
        {
            var db = With("picture", "items/gem", "fx/fire"); var f = new Frame(db); f.Sprite("items", "gem", 100, 100); Assert.That(f.Sprites.Single().Sheet.name, Is.EqualTo("fx"));
            db = With("picture", "boar/walk", "vulture/fly"); f = new Frame(db); f.Clip("boar", "walk", .3f, 100, 100); Assert.That(f.Sprites.Single().Sheet.name, Is.EqualTo("vulture"));
        }
        [Test] public void WrongSwapsAreExplained() { Assert.That(With("sound", "jump", "no_such").Problems.Single(), Does.Contain("no_such")); Assert.That(With("hat", "a", "b").Problems.Single(), Does.Contain("Known")); Assert.That(With("picture", "items/gem", "items/none").Problems.Single(), Does.Contain("items/none")); }
        [Test] public void APackReplacesOnlyWhatItHolds()
        {
            var c = new TestContent(); c.Extra["Config/game.json"] = "{\"looks\":[{\"name\":\"x\",\"packs\":[\"mine\"]}]}"; c.Extra["Packs/mine/Foes/boar.json"] = "{\"id\":\"boar\",\"sheet\":\"boar\",\"hp\":9,\"attackClip\":\"charge\"}"; c.Extra["Packs/mine/Sheets/wolf@64x48.png"] = "256x96";
            var db = ContentBuilder.Build(c, "x"); Assert.That(db.Foes["boar"].hp, Is.EqualTo(9)); Assert.That(db.Foes.ContainsKey("vulture")); Assert.That(db.Pictures["wolf"], Is.EqualTo("Packs/mine/Sheets/wolf@64x48")); Assert.That(db.Sheet("wolf").Clip("walk").frames.Count, Is.EqualTo(4));
        }
        [Test] public void EveryPanelAndEffectDraws()
        {
            foreach (var panel in Registry.Panels.All) { var db = TestContent.Load(); db.Look.panel = panel; foreach (var s in db.Chapters[0].stages) { s.effects.Clear(); s.effects.AddRange(Registry.Effects.All); } var g = new GameFlow(db); var f = new Frame(db); for (int s = 0; s < db.Chapters[0].stages.Count; s++) { g.GoTo(0, s); for (int i = 0; i < 60; i++) g.Step(default); g.Draw(f); Assert.That(f.Sprites.Count, Is.GreaterThan(20)); } }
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
            var g = new GameFlow(TestContent.Load(), seed); var robot = new Robot(); int last = g.G.Content.Chapters[0].stages.Count - 1;
            for (int i = 0; i < 60 * 600 && !(g.Chapter == 0 && g.Index == last); i++) { g.Step(robot.Think(g)); Assert.That(robot.Stuck, Is.LessThan(60 * 30), $"stuck on the way to stop {robot.Next}"); }
            Assert.That(g.Index, Is.EqualTo(last), "never reached the end");
        }
    }
}
