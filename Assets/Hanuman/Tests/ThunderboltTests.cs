using System.Collections.Generic;
using System.Linq;
using Hanuman.Core;
using NUnit.Framework;

namespace Hanuman.Tests
{
    /// <summary>Chapter 2: the chase, the thunderbolt, the fall and the day the wind stopped.</summary>
    public class ThunderboltTests
    {
        static int Chapter(ContentDb db) => db.Chapters.FindIndex(c => c.id == "thunderbolt");
        static GameFlow At<T>(out T stage, int seed = 1) where T : Stage
        {
            var db = TestContent.Load(); var g = new GameFlow(db, seed); int c = Chapter(db); for (int i = 0; i < db.Chapters[c].stages.Count; i++) { g.GoTo(c, i); if (g.Stage is T s) { stage = s; return g; } }
            throw new System.InvalidOperationException(typeof(T).Name);
        }
        static void Run(GameFlow g, int steps, Intent i = default) { for (int n = 0; n < steps; n++) g.Step(i); }
        static float MeterOf(Stage s) => s.Meter(out _, out _);

        [Test] public void ItFollowsTheFirstChapter()
        {
            var db = TestContent.Load(); var g = new GameFlow(db); g.GoTo(0, db.Chapters[0].stages.Count - 1); Assert.That(g.G.MoreToCome); Run(g, 90); g.Step(new Intent { Jump = true }); Assert.That(db.Chapters[g.Chapter].id, Is.EqualTo("thunderbolt")); Assert.That(g.Index, Is.EqualTo(0));
            g.GoTo(db.Chapters.Count - 1, 0); Assert.That(g.G.MoreToCome, Is.False);
        }
        [Test] public void ItCanBeFinished([Values(1, 2, 3, 4)] int seed, [Values(false, true)] bool god)
        {
            var db = TestContent.Load(); var g = new GameFlow(db, seed); if (god) g.G.Power = db.Powers.powers[0]; int c = Chapter(db), last = db.Chapters[c].stages.Count - 1, rests = 0; bool was = false; g.GoTo(c, 0); var robot = new Robot(); var seen = new HashSet<string>();
            for (int i = 0; i < 60 * 600 && g.Index != last; i++) { g.Step(robot.Think(g)); seen.Add(g.Stage.GetType().Name); if (g.Resting && !was) rests++; was = g.Resting; }
            Assert.That(g.Index, Is.EqualTo(last), "never reached the end"); Assert.That(seen.Count, Is.EqualTo(db.Chapters[c].stages.Count)); Assert.That(rests, Is.LessThan(god ? 1 : 12)); TestContext.WriteLine($"rests {rests}, time {g.G.PlayTime:0} s, strength {g.G.Strength}");
        }
        [Test] public void AStormFlightHasNoHeat() { var g = At<FlightStage>(out var s); Run(g, 60 * 20); Assert.That(s.Heat, Is.EqualTo(0)); Assert.That(s.Things.Any(t => t.Kind == "fire"), Is.False); Assert.That(MeterOf(s), Is.EqualTo(s.Progress)); }
        [Test] public void IndraIsNotBeatenHeOnlyHasEnough()
        {
            var g = At<FlightStage>(out var s); s.Progress = 1; Run(g, 2); var boss = (Airavata)s.Boss; for (int i = 0; i < boss.Full; i++) boss.Hit(s, g.G); Assert.That(boss.Fleeing); Assert.That(g.G.Message, Does.StartWith("INDRA")); Run(g, 60 * 5); Assert.That(g.Stage, Is.InstanceOf<ThunderboltStage>());
        }
        [Test] public void PressingAllTheTimeIsNotEnough([Values(1, 2, 3)] int seed)
        {
            var g = At<FlightStage>(out var s, seed); s.Progress = 1; bool rested = false; for (int i = 0; i < 60 * 90 && !rested; i++) { g.Step(new Intent { Action = true, ActionHeld = true }); rested = g.Resting; if (!(g.Stage is FlightStage)) break; } Assert.That(rested, "he won without looking");
        }
        [Test] public void ASpinInTimeSendsLightningBack([Values(true, false)] bool inTime)
        {
            var g = At<FlightStage>(out var s); s.Progress = 1; Run(g, 60 * 7); s.ClearThings(); g.Step(new Intent { Action = true }); Run(g, inTime ? 2 : 18); var o = new FlightStage.Flyer { Kind = "spark", Returns = true, X = s.X + 20, Y = s.Y, Vx = -1, R = 12 }; s.Add(o); int full = s.Boss.Strength; g.Step(default); Assert.That(o.Back, Is.EqualTo(inTime)); Assert.That(o.Gone, Is.Not.EqualTo(inTime)); Assert.That(s.Boss.Strength, Is.EqualTo(full));
        }
        [Test] public void StrengthComesBackOnTheWay()
        {
            var g = At<FallStage>(out var fall); g.G.Strength = 2; for (int i = 0; i < 4; i++) { fall.Things.Add(new FallStage.Thing { Kind = "gust", X = fall.X, Y = fall.Y }); g.Step(default); } Assert.That(g.G.Strength, Is.EqualTo(3));
            g.GoTo(0, 1); g.G.Strength = 1; g.GoTo(Chapter(g.G.Content), 0); Assert.That(g.G.Strength, Is.EqualTo(g.G.Content.Hero.strength));
        }
        [Test] public void HisBoltShowsBeforeItStrikes()
        {
            var g = At<FlightStage>(out var s); s.Progress = 1; Run(g, 2); var boss = (Airavata)s.Boss; int warned = 0; for (int i = 0; i < 60 * 40 && warned == 0; i++) { g.G.Strength = 6; g.Step(default); if (boss.Threat(s.X, s.Y) > .5f) warned = i; } Assert.That(warned, Is.GreaterThan(0));
            s.Safe = 0; s.ClearThings(); g.G.Strength = 6; for (int i = 0; i < 60; i++) { s.ClearThings(); g.Step(default); } Assert.That(g.G.Strength, Is.LessThan(6), "standing still is punished");
        }
        [Test] public void GustsFillTheWindAndTheFallEnds()
        {
            var g = At<FallStage>(out var s); s.Things.Add(new FallStage.Thing { Kind = "gust", X = s.X, Y = s.Y }); g.Step(default); Assert.That(s.Wind, Is.GreaterThan(0)); s.Progress = .9999f; Run(g, 5); Assert.That(s.Landing); Run(g, 60 * 6); Assert.That(g.Stage, Is.InstanceOf<StillnessStage>());
        }
        [Test] public void BreathIsTakenFromThoseHePasses()
        {
            var g = At<StillnessStage>(out var s); var o = new StillnessStage.Life { Sheet = "boar", Clip = "walk", X = s.X, Y = s.Y, Flies = true, Breath = 1 }; s.Lives.Add(o); Run(g, 30); Assert.That(o.Still); Assert.That(s.Taken, Is.EqualTo(1)); Run(g, 30); Assert.That(s.Taken, Is.EqualTo(1), "only once");
        }
        [Test] public void EachPartIsSavedWhereItWas()
        {
            var g = At<FallStage>(out var fall); fall.Progress = .5f; var save = g.Save(); g.GoTo(0, 1); g.Load(save); Assert.That(((FallStage)g.Stage).Progress, Is.EqualTo(.5f));
            g = At<StillnessStage>(out var still); still.Taken = 7; save = g.Save(); g.GoTo(0, 1); g.Load(save); Assert.That(((StillnessStage)g.Stage).Taken, Is.EqualTo(7)); Assert.That(save.chapter, Is.EqualTo("thunderbolt"));
        }
        [Test] public void EveryWordFitsThePanel() { var db = TestContent.Load(); foreach (var s in db.Chapters[Chapter(db)].stages) foreach (var l in s.lines.Append(s.text ?? "")) Assert.That(Frame.TextWidth(l), Is.LessThan(540), l); }
    }
}
