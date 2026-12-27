using System;
using System.Collections.Generic;
using System.Linq;
using Hanuman.Core;
using NUnit.Framework;

namespace Hanuman.Tests
{
    /// <summary>Chapters 3 to 7: the gifts, the curse, the Sun's student, Lanka and the war.</summary>
    public class StoryTests
    {
        static readonly string[] Later = { "gifts", "curse", "student", "lanka", "war" };
        static IEnumerable<string> Parts() { var db = TestContent.Load(); foreach (var c in db.Chapters) if (Later.Contains(c.id)) for (int i = 0; i < c.stages.Count - 1; i++) yield return $"{c.id} {i} {(string.IsNullOrEmpty(c.stages[i].level) ? c.stages[i].type : c.stages[i].level)}"; }

        static GameFlow Start(string part, int seed, bool god, out int index)
        {
            var p = part.Split(' '); var db = TestContent.Load(); var g = new GameFlow(db, seed); if (god) g.G.Power = db.Powers.powers[0]; index = int.Parse(p[1]); g.GoTo(db.Chapters.FindIndex(c => c.id == p[0]), index); return g;
        }
        /// <summary>Every part of every chapter can be won, by a player who plays plainly, without god mode.</summary>
        [Test] public void EveryPartCanBeFinished([ValueSource(nameof(Parts))] string part, [Values(1, 2)] int seed)
        {
            var g = Start(part, seed, false, out int index); var robot = new Robot(); int rests = 0; bool was = false; float start = g.G.PlayTime; string where = ""; var frame = new Frame(g.G.Content);
            for (int i = 0; i < 60 * 420 && g.Index == index; i++)
            {
                g.Step(robot.Think(g)); if (i % 20 == 0) g.Draw(frame); if (g.Resting && !was) rests++; was = g.Resting;
                if (g.Stage is PlatformStage p) { where = $"at column {p.Hero.X / 32:0.0}, row {p.Hero.Y / 32:0.0}, wave {p.Wave}, on the way to stop {robot.Next}, foes {string.Join(" ", p.Entities.OfType<Foe>().Where(e => !e.Defeated && Math.Abs(e.X - p.Hero.X) < 400).Select(e => $"{e.Stats.id}:{e.Health:0.0}@{e.X / 32:0},{e.Y / 32:0}"))}, signals {string.Join(" ", p.Signals)}, left {string.Join(" ", p.Entities.OfType<OneOfMany>().Where(e => !e.On && e.Counts).Select(e => $"{e.X / 32:0},{e.Y / 32:0}"))}"; Assert.That(robot.Stuck, Is.LessThan(60 * 240), "stuck " + where); }
            }
            Assert.That(g.Index, Is.EqualTo(index + 1), $"never finished, {rests} rests, {where}"); TestContext.WriteLine($"{part}: {rests} rests, {g.G.PlayTime - start:0} s"); Assert.That(rests, Is.LessThan(20), "much too hard");
        }

        static void Run(GameFlow g, int steps, Intent i = default) { for (int n = 0; n < steps; n++) g.Step(i); }
        static ContentDb Flat(string hero, params EntityData[] things)
        {
            var db = TestContent.Load(); var l = new LevelData { id = "flat", spawnX = 5, spawnY = 14 }; for (int y = 0; y < 18; y++) l.tiles.Add(new string(y < 15 ? ' ' : '#', 60)); l.entities.AddRange(things);
            db.Levels["flat"] = l; db.Chapters.Clear(); db.Chapters.Add(new ChapterData { id = "t", hero = hero, stages = { new StageData { type = "platform", level = "flat" } } }); return db;
        }

        [Test] public void EveryWordFitsThePanel()
        {
            var db = TestContent.Load(); void Fits(string t)
            {
                int rows = 1; string row = ""; foreach (var word in (t ?? "").Split(' ')) { string n = row.Length == 0 ? word : row + " " + word; if (Frame.TextWidth(n) > 288) { rows++; row = word; } else row = n; } Assert.That(rows, Is.LessThan(3), t);
            }
            foreach (var c in db.Chapters) foreach (var s in c.stages) { foreach (var l in s.lines) Fits(l); Fits(s.text); foreach (var q in s.gifts) { Fits(q.text); Fits(q.after); } }
            foreach (var l in db.Levels.Values) { foreach (var t in l.intro) Fits(t); Fits(l.spikeText); foreach (var w in l.waves) { Fits(w.text); foreach (var e in w.foes) { Fits(e.text); Fits(e.after); } } foreach (var e in l.entities) { Fits(e.text); Fits(e.after); } }
        }
        [Test] public void TheStoryEndsOnce()
        {
            var db = TestContent.Load(); Assert.That(db.Chapters.Select(c => c.id), Is.EqualTo(new[] { "sun_fruit", "thunderbolt", "gifts", "curse", "student", "lanka", "war" }.Skip(db.Chapters[0].id == "sun_fruit" ? 0 : 1).Prepend(db.Chapters[0].id).Distinct())); foreach (var c in db.Chapters) Assert.That(c.stages.Last().type, Is.EqualTo("end"));
            var g = new GameFlow(db); g.GoTo(db.Chapters.Count - 1, 0); Assert.That(g.G.MoreToCome, Is.False); g.GoTo(2, 0); Assert.That(g.G.MoreToCome);
        }
        [Test] public void EachPartOfHisLifeHasItsOwnHanuman()
        {
            var db = TestContent.Load(); var g = new GameFlow(db); int At(string id) => db.Chapters.FindIndex(c => c.id == id); g.GoTo(At("gifts"), 0); Assert.That(g.G.Hero.sheet, Is.EqualTo("hero"));
            g.GoTo(At("curse"), 0); int mighty = g.G.HeroDamage; g.GoTo(At("curse"), 2); Assert.That(g.G.HeroDamage, Is.LessThan(mighty)); g.GoTo(At("lanka"), 0); Assert.That(g.G.Hero.sheet, Is.EqualTo("hanuman_adult")); Assert.That(g.G.Strength, Is.EqualTo(g.G.Hero.strength)); g.GoTo(0, 0); Assert.That(g.G.Hero, Is.SameAs(db.Hero));
        }
        [Test] public void AJumpAtTheLastMomentClearsSpikes([Values("", "adult")] string hero, [Values(-1, 1)] int dir)
        {
            int wide = hero == "" ? 2 : 3; var db = Flat(hero); db.Levels["flat"].tiles[14] = new string(' ', 20) + new string('^', wide) + new string(' ', 40 - wide); db.Levels["flat"].spawnX = dir > 0 ? 14 : 28; float edge = dir > 0 ? 20 * 32 : (20 + wide) * 32;
            for (int gap = 1; gap < 14; gap += 2) { var g = new GameFlow(db); var w = (PlatformStage)g.Stage; while ((edge - w.Hero.X) * dir > gap + 2) g.Step(new Intent { X = dir }); g.Step(new Intent { X = dir, Jump = true, JumpHeld = true }); for (int i = 0; i < 70; i++) g.Step(new Intent { X = dir, JumpHeld = true }); Assert.That(g.G.Strength, Is.EqualTo(g.G.Hero.strength), $"{gap} pixels before them"); Assert.That((w.Hero.X - edge) * dir, Is.GreaterThan(wide * 32)); }
        }
        [Test] public void StandingInSpikesStillHurts() { var db = Flat("adult"); db.Levels["flat"].tiles[14] = new string(' ', 8) + "^^^" + new string(' ', 49); var g = new GameFlow(db); Run(g, 60, new Intent { X = 1 }); Assert.That(g.G.Strength, Is.LessThan(g.G.Hero.strength)); }
        [Test] public void SmallHeIsNotNoticedAndFitsUnderStone()
        {
            var db = Flat("adult", new EntityData { type = "rakshasa_guard", x = 9, y = 14, a = 8, b = 10 }); for (int y = 0; y < 14; y++) db.Levels["flat"].tiles[y] = new string(' ', 14) + "###" + new string(' ', 43);
            var g = new GameFlow(db); var w = (PlatformStage)g.Stage; for (int i = 0; i < 60 * 9; i++) g.Step(new Intent { X = 1, Y = 1 }); Assert.That(w.Hero.X, Is.GreaterThan(17 * 32)); Assert.That(g.G.Strength, Is.EqualTo(g.G.Hero.strength)); Run(g, 30); Assert.That(w.Hero.Small, Is.False);
            g = new GameFlow(db); w = (PlatformStage)g.Stage; for (int i = 0; i < 60 * 9; i++) g.Step(new Intent { X = 1 }); Assert.That(w.Hero.X, Is.LessThan(14 * 32), "standing tall he does not fit"); Assert.That(g.G.Strength, Is.LessThan(g.G.Hero.strength));
        }
        [Test] public void HeStaysSmallUnderLowStone()
        {
            var db = Flat("adult"); for (int y = 0; y < 14; y++) db.Levels["flat"].tiles[y] = new string(' ', 8) + "######" + new string(' ', 46); var g = new GameFlow(db); var w = (PlatformStage)g.Stage; while (w.Hero.X < 11 * 32) g.Step(new Intent { X = 1, Y = 1 }); Run(g, 60); Assert.That(w.Hero.Small); Run(g, 30, new Intent { Jump = true, JumpHeld = true }); Assert.That(w.Hero.Small); Assert.That(w.Hero.Y, Is.InRange(14 * 32f, 15 * 32f));
        }
        [Test] public void ABeatenBossOpensTheWayAndStaysBeaten()
        {
            var db = Flat("adult", new EntityData { type = "ravana", x = 20, y = 14, a = 10, b = 40, id = "king" }, new EntityData { type = "exit", x = 8, y = 14, needs = "king", text = "no" }); var g = new GameFlow(db); var w = (PlatformStage)g.Stage; var boss = w.Entities.OfType<Foe>().Single();
            Run(g, 60 * 2, new Intent { X = 1 }); g.G.Strength = 8; Assert.That(g.Stage, Is.SameAs(w), "the way is shut"); for (int i = 0; i < 200 && !boss.Beaten; i++) boss.Struck(w, new Shot { X = boss.X, Y = boss.CenterY, Vx = 1, Damage = 1 }); Assert.That(boss.Beaten); Assert.That(w.Signals, Does.Contain("king"));
            w.Retry(); Assert.That(w.Entities.OfType<Foe>().Where(e => !e.Beaten), Is.Empty, "he does not come back");
        }
        [Test] public void WavesAreRememberedInASave()
        {
            var db = TestContent.Load(); var g = new GameFlow(db); int c = db.Chapters.FindIndex(q => q.id == "lanka"), s = db.Chapters[c].stages.FindIndex(q => q.level == "ashoka_grove"); g.GoTo(c, s); var robot = new Robot(); var w = (PlatformStage)g.Stage; for (int i = 0; i < 60 * 300 && w.Wave < 2; i++) { g.G.Strength = 8; g.Step(robot.Think(g)); } Assert.That(w.Wave, Is.EqualTo(2));
            var save = g.Save(); g.GoTo(0, 0); g.Load(save); w = (PlatformStage)g.Stage; for (int i = 0; i < 60 * 4 && w.Wave < 2; i++) { g.G.Strength = 8; g.Step(default); } Assert.That(w.Wave, Is.EqualTo(2)); Assert.That(w.Entities.OfType<Foe>(), Is.Not.Empty); Assert.That(g.G.Hero.sheet, Is.EqualTo("hanuman_adult"));
        }
        [Test] public void AVerseSaidWrongIsGivenAgain()
        {
            var db = TestContent.Load(); var g = new GameFlow(db); g.GoTo(db.Chapters.FindIndex(q => q.id == "student"), 1); var s = (LessonStage)g.Stage; while (!s.Listening) g.Step(default); var verse = s.Verse.ToArray(); int wrong = (verse[0] + 1) % 4; Intent Press(int w) => new Intent { X = w == 1 ? 1 : w == 3 ? -1 : 0, Y = w == 2 ? 1 : w == 0 ? -1 : 0 };
            int before = g.G.Strength; g.Step(default); g.Step(Press(wrong)); Assert.That(g.G.Strength, Is.EqualTo(before - 1)); while (!s.Listening) g.Step(default); Assert.That(s.Verse, Is.EqualTo(verse)); foreach (int v in verse) { g.Step(Press(v)); g.Step(default); } Assert.That(s.Learned, Is.EqualTo(1));
        }
        [Test] public void AGiftMakesThatPowerHarmless()
        {
            var db = TestContent.Load(); var g = new GameFlow(db); int c = db.Chapters.FindIndex(q => q.id == "gifts"); g.GoTo(c, db.Chapters[c].stages.FindIndex(q => q.type == "gifts")); var s = (GiftsStage)g.Stage; Run(g, 60 * 2); s.X = s.GiftX; s.Y = s.GiftY; g.Step(default); Assert.That(s.Has); g.G.Strength = 3; s.Safe = 0; int gems = g.G.Gems; s.Drops.Add(new GiftsStage.Drop { X = s.X, Y = s.Y }); g.Step(default); Assert.That(g.G.Strength, Is.EqualTo(3)); Assert.That(g.G.Gems, Is.EqualTo(gems + 1));
        }
        /// <summary>The spikes in the long hall of the palace can be jumped from both sides, also from standing where he is put back.</summary>
        [Test] public void ThePalaceSpikesCanBeJumpedBothWays([Values(-1, 1)] int dir)
        {
            var db = TestContent.Load(); int c = db.Chapters.FindIndex(x => x.id == "lanka"); var g = new GameFlow(db, 1); g.G.Power = db.Powers.powers[0]; g.GoTo(c, db.Chapters[c].stages.FindIndex(x => x.level == "ravanas_palace"));
            var w = (PlatformStage)g.Stage; for (int i = 0; i < 900; i++) g.Step(new Intent { Jump = i % 20 == 0 }); w.Entities.Clear();
            // The outer edges of the spikes. He stands where the game puts him back after he has touched them.
            int row = 30, cell = 45; while (w.Map.At(cell, row) != Tile.Spikes) cell++; float left = cell * Tile.Size; while (w.Map.At(cell, row) == Tile.Spikes) cell++; float right = cell * Tile.Size, goal = dir > 0 ? right : left;
            w.Hero.X = dir > 0 ? left - 33 : right + 32; w.Hero.Y = (row + 1) * Tile.Size; w.Hero.Vx = w.Hero.Vy = 0; g.Step(new Intent());
            for (int i = 0; i < 100; i++) g.Step(new Intent { X = dir, Jump = i == 0, JumpHeld = true });
            Assert.That((w.Hero.X - goal) * dir, Is.GreaterThan(0), $"fell short, back at {w.Hero.X}");
        }

        [Test] public void MistakesInTheNewPartsAreReported()
        {
            var db = TestContent.Load(); var c = db.Chapters.First(q => q.id == "lanka"); c.stages[0].actors[0].sheet = "nobody"; c.stages[0].cues.Add(new CueData { line = 99 }); c.stages[4].hazards.Add("cheese"); c.stages[5].hero = "ghost"; db.Levels["golden_wall"].entities.First(e => e.type == "exit").needs = "moonlight"; db.Levels["gate_arch"].waves[0].foes[0].type = "duck";
            string all = string.Join("\n", ContentCheck.Run(db)); foreach (var word in new[] { "nobody", "line 99", "cheese", "ghost", "moonlight", "duck" }) Assert.That(all, Does.Contain(word));
        }
    }
}
