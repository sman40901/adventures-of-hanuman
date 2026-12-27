using System;
using System.Collections.Generic;
using System.Linq;
using Hanuman.Core;
using NUnit.Framework;

namespace Hanuman.Tests
{
    /// <summary>Vayu helps a player who is stuck, and what he says is true.</summary>
    public class HelperTests
    {
        static readonly Intent Left = new Intent { X = -1 }; static IEnumerable<string> Levels() => TestContent.Load().Levels.Values.Where(l => l.way.Count > 0).Select(l => l.id);
        static GameFlow At(string level, out PlatformStage w)
        {
            var db = TestContent.Load(); for (int c = 0; c < db.Chapters.Count; c++) for (int i = 0; i < db.Chapters[c].stages.Count; i++) if (db.Chapters[c].stages[i].type == "platform" && db.Chapters[c].stages[i].level == level)
            { var g = new GameFlow(db); g.GoTo(c, i); w = (PlatformStage)g.Stage; for (int n = 0; n < 900 && w.Talking; n++) g.Step(new Intent { Jump = n % 30 == 0 }); g.G.Power = db.Powers.powers[0]; return g; }
            throw new Exception(level);
        }
        static int Rows(string t) { int rows = 1; string row = ""; foreach (var word in t.Split(' ')) { string n = row.Length == 0 ? word : row + " " + word; if (Frame.TextWidth(n) > 288) { rows++; row = word; } else row = n; } return rows; }

        [Test] public void AHintComesFirstAndTheExactWayLater()
        {
            var g = At("sumeru_shrine", out var w); var d = g.G.Content.Help; float x = w.Hero.X; int given = 0; var said = new List<string>(); var when = new List<float>(); float start = g.G.PlayTime;
            for (int i = 0; i < 60 * (int)(d.exact + 30); i++) { w.Hero.X = x; g.Step(Left); if (g.Helper.Given > given) { given++; said.Add(g.G.Message); when.Add(g.G.PlayTime - start); } }
            Assert.That(said.Count, Is.EqualTo(2)); Assert.That(when[0], Is.EqualTo(d.first).Within(3)); Assert.That(when[1], Is.EqualTo(d.exact).Within(3)); Assert.That(said, Has.All.StartsWith("VAYU: ")); Assert.That(said[1], Does.Contain("Go right")); Assert.That(said[0], Is.Not.EqualTo(said[1]));
        }
        [Test] public void NobodyIsDisturbedWhileGettingOnOrAway()
        {
            var g = At("sumeru_shrine", out var w); float x = w.Hero.X; for (int i = 0; i < 60 * 400; i++) { w.Hero.X = x; g.Step(default); } Assert.That(g.Helper.Given, Is.Zero, "nobody is playing");
            for (int i = 0; i < 60 * 90; i++) { w.Hero.X = x; g.Step(Left); } Assert.That(g.Helper.Still, Is.GreaterThan(80)); for (int i = 0; i < 60 * 4; i++) g.Step(new Intent { X = 1, Jump = i % 40 == 0, JumpHeld = true }); Assert.That(g.Helper.Still, Is.LessThan(5), "somewhere new"); Assert.That(g.Helper.Given, Is.Zero);
        }
        [Test] public void ManyFallsInOnePlaceBringAHintAtOnce()
        {
            var g = At("sumeru_shrine", out var w); g.Step(Left); for (int i = 0; i < g.G.Content.Help.falls; i++) { Assert.That(g.Helper.Given, Is.Zero); g.Helper.Fell(); } g.Step(Left); Assert.That(g.Helper.Given, Is.EqualTo(1)); Assert.That(g.Helper.Blowing);
            var f = new Frame(g.G.Content); for (int i = 0; i < 60; i++) g.Step(Left); g.Draw(f); int with = f.Sprites.Count; for (int i = 0; i < 60 * 12; i++) g.Step(Left); g.Draw(f); Assert.That(f.Sprites.Count, Is.LessThan(with), "the wind dies down");
        }
        [Test] public void NothingTalksOverVayu() { var g = At("sumeru_shrine", out _); g.G.Insist("VAYU: Up!", 5); g.G.Say("A sign."); Assert.That(g.G.Message, Is.EqualTo("VAYU: Up!")); for (int i = 0; i < 60 * 6; i++) g.G.Step(GameFlow.Dt); Assert.That(g.G.Message, Is.EqualTo("A sign.")); }
        [Test] public void HeCanBeTurnedOff() { var g = At("sumeru_shrine", out var w); g.G.Content.Help.first = 0; float x = w.Hero.X; for (int i = 0; i < 60 * 400; i++) { w.Hero.X = x; g.Step(Left); } Assert.That(g.Helper.Given, Is.Zero); }

        /// <summary>The robot walks the way that is written in the level. Everywhere on it Vayu points on, not back, in words that fit the panel.</summary>
        [Test] public void EverywhereOnTheWayHePointsOn([ValueSource(nameof(Levels))] string level)
        {
            var g = At(level, out var w); var robot = new Robot(); int index = g.Index, asked = 0; var said = new HashSet<string>();
            for (int i = 0; i < 60 * 200 && g.Index == index; i++)
            {
                g.Step(robot.Think(g)); if (g.Stage != w || i % 30 != 0 || !w.Hero.Grounded || robot.Next >= w.Level.way.Count || robot.Stuck > 60 * 6) continue; int n = w.NextPlace();
                Assert.That(n, Is.InRange(robot.Next - 2, robot.Next + 2), $"at {w.Hero.X / 32:0.0}, {w.Hero.Y / 32:0.0} the way goes to place {robot.Next}, not {n}"); asked++;
                foreach (bool exact in new[] { false, true }) { string t = w.Help(exact, out _, out _); Assert.That(t, Is.Not.Null.And.Not.Empty); if (said.Add(t)) Assert.That(Rows("VAYU: " + t), Is.LessThan(3), t); }
            }
            Assert.That(g.Index, Is.Not.EqualTo(index), "finished"); Assert.That(asked, Is.GreaterThan(3)); foreach (var t in said) TestContext.WriteLine(t);
        }
        [Test] public void WithoutTheKeyHeSendsHimUpAndNotToTheShutGate()
        {
            At("sumeru_shrine", out var w); w.Hero.X = 45 * 32; w.Hero.Y = 22 * 32; string t = w.Help(true, out float dx, out _); Assert.That(dx, Is.LessThan(0), t); Assert.That(t, Does.StartWith("Go left")); Assert.That(t, Does.Contain("climb the ladder up"));
            w.Signals.Add("upper_lever"); w.Items["sun_key"] = "key"; t = w.Help(true, out dx, out _); Assert.That(dx, Is.GreaterThan(0), t);
        }
        [Test] public void AtAShutExitHePointsToWhatIsLeft()
        {
            At("hermitage", out var w); foreach (var e in w.Entities.OfType<OneOfMany>()) if (e.Data.x != 17) e.On = true; w.Hero.X = 92 * 32; w.Hero.Y = 18 * 32; string t = w.Help(true, out float dx, out _); Assert.That(dx, Is.LessThan(-2000)); Assert.That(t, Does.Contain("left there"));
        }
        [Test] public void EveryPartWhereOneCanBeStuckHasHelp()
        {
            var db = TestContent.Load(); foreach (var c in db.Chapters) foreach (var s in c.stages)
            {
                if (s.type == "platform") { var l = db.Levels[s.level]; Assert.That(l.way.Count, Is.GreaterThan(1), l.id); Assert.That(l.way.Count(p => !string.IsNullOrEmpty(p.hint)), Is.GreaterThan(1), l.id); foreach (var p in l.way) if (!string.IsNullOrEmpty(p.hint)) Assert.That(Rows("VAYU: " + p.hint), Is.LessThan(3), p.hint); }
                if (new[] { "flight", "fall", "stillness", "gifts", "lesson" }.Contains(s.type)) { Assert.That(s.hints.Count, Is.EqualTo(2), $"{c.id} {s.type}"); foreach (var t in s.hints) Assert.That(Rows("VAYU: " + t), Is.LessThan(3), t); }
            }
        }
        [Test] public void AFlightHelpsToo() { var db = TestContent.Load(); int c = db.Chapters.FindIndex(q => q.id == "lanka"), i = db.Chapters[c].stages.FindIndex(q => q.boss == "surasa"); var g = new GameFlow(db); g.GoTo(c, i); g.Step(Left); for (int n = 0; n < db.Help.falls; n++) g.Helper.Fell(); g.Step(Left); Assert.That(g.G.Message, Is.EqualTo("VAYU: " + db.Chapters[c].stages[i].hints[0])); }

        // ---- Boxes ----
        /// <summary>Walls and ceilings stop the head that is drawn, not a point at his chest.</summary>
        [Test] public void TheGrownHanumanIsAsTallAsHeIsDrawn()
        {
            var db = TestContent.Load(); foreach (var id in new[] { "adult", "adult_burning", "adult_rama" }) { var h = db.HeroOf(id); var p = db.Sheets[h.sheet].At("idle", 0); float drawn = p.oy / (float)db.Sheets[h.sheet].scale; Assert.That(h.tall, Is.InRange(drawn - 10, drawn + 2), id); }
            var g = At("riksha_cave", out var w); var k = w.Hero; float top = 1e9f; for (int i = 0; i < 60 * 40; i++) { g.Step(new Intent { X = i / 200 % 2 == 0 ? 1 : -1, Jump = i % 50 == 0, JumpHeld = true }); if (!k.Small && !k.Climbing) Assert.That(w.Map.SolidPixel(k.X, k.Y - g.G.Hero.tall + 3), Is.False, $"his head is in the stone at {k.X / 32:0.0}, {k.Y / 32:0.0}"); top = Math.Min(top, k.Y); }
        }
        /// <summary>Whoever stands on the ground is struck from his feet to his shoulders, and can still be jumped over.</summary>
        [Test] public void EnemiesAreHitWhereTheyAreDrawn()
        {
            var db = TestContent.Load(); foreach (var f in db.Foes.Values)
            {
                if (f.behaviour == "swooper") continue; var sheet = db.Sheets[f.sheet]; float drawn = sheet.At(f.walkClip, 0).oy / (float)sheet.scale * f.size, top = -f.centerY + f.hitH; Assert.That(top, Is.InRange(drawn * .7f, drawn * 1.2f), $"{f.id} is drawn {drawn:0} tall and hit up to {top:0}"); Assert.That(-f.centerY - f.hitH, Is.LessThan(6), f.id + ": stones pass under it");
                float clear = f.touchH - (56 / 2f + f.centerY); Assert.That(clear, Is.LessThan(100), f.id + " cannot be jumped over");
            }
        }
    }
}
