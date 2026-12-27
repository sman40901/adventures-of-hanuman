using System;
using System.Collections.Generic;
using System.Linq;
using Hanuman.Core;
using NUnit.Framework;

namespace Hanuman.Tests
{
    /// <summary>Keeps players as text, as the real store does, so that what is not written is really lost.</summary>
    public sealed class TextStore : IProfileStore
    {
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>(); public bool Full;
        public IEnumerable<ProfileData> All() => Files.Values.Select(new TestContent().Parse<ProfileData>).ToList();
        public void Write(ProfileData p) { if (Full) throw new System.IO.IOException("disk full"); Files[p.id] = TestContent.Write(p); }
    }

    public class SessionTests
    {
        static Session New(TextStore store, ContentDb db = null) => new Session(db ?? TestContent.Load(), store);
        static void Run(Session s, int steps, Intent i = default) { for (int n = 0; n < steps; n++) { s.Step(i); s.Tick(GameFlow.Dt); } }
        static void Press(Session s) => s.Menu(new MenuInput { Confirm = true });
        static void Pick(Session s, string text) { for (int i = 0; i < 20 && !s.Rows()[s.At].Text.Contains(text); i++) s.Menu(new MenuInput { Y = 1 }); Assert.That(s.Rows()[s.At].Text, Does.Contain(text)); Press(s); }
        static void Start(Session s) { Run(s, 30); s.Step(new Intent { Jump = true }); }
        static Session Named(string name, TextStore store = null, ContentDb db = null) { var s = New(store ?? new TextStore(), db); Start(s); if (s.ScreenId == "players") Pick(s, "NEW PLAYER"); s.Menu(new MenuInput { Typed = name }); Press(s); return s; }
        static Session Playing(string name, TextStore store = null, ContentDb db = null) { var s = Named(name, store, db); Pick(s, "NEW GAME"); SkipTalk(s); return s; }
        static void SkipTalk(Session s) { for (int i = 0; i < 20; i++) { Run(s, 25); s.Step(new Intent { Jump = true }); } Run(s, 60); }
        static PlatformStage Level(Session s) => (PlatformStage)s.Game.Stage;

        [Test] public void TheFirstStartAsksForAName()
        {
            var store = new TextStore(); var s = New(store); Assert.That(s.MenuOpen, Is.False); Start(s); Assert.That(s.ScreenId, Is.EqualTo("name")); Press(s); Assert.That(s.ScreenId, Is.EqualTo("name"), "an empty name is no name");
            s.Menu(new MenuInput { Typed = "Raviü\b\bi\n" }); Assert.That(s.TypedName, Is.EqualTo("Rai")); Press(s); Assert.That(s.ScreenId, Is.EqualTo("main")); Assert.That(s.Named("{name}"), Is.EqualTo("Rai")); Assert.That(store.Files.Count, Is.EqualTo(1));
            s = New(store); Start(s); Assert.That(s.ScreenId, Is.EqualTo("players")); Press(s); Assert.That(s.Player.name, Is.EqualTo("Rai"));
        }
        [Test] public void TheSameNameOpensTheSamePlayer() { var store = new TextStore(); Named("Ravi", store); var s = Named("RAVI", store); Assert.That(s.Players.Count, Is.EqualTo(1)); Assert.That(s.Player.name, Is.EqualTo("Ravi")); }
        [Test] public void ANameCanBeEnteredWithoutAKeyboard() { var s = New(new TextStore()); Start(s); s.Menu(new MenuInput { Y = 1 }); s.Menu(new MenuInput { Y = 1 }); s.Menu(new MenuInput { X = 1 }); s.Menu(new MenuInput { Y = -1 }); Assert.That(s.TypedName, Is.EqualTo("B9")); s.Menu(new MenuInput { X = -1 }); Assert.That(s.TypedName, Is.EqualTo("B")); }

        [Test] public void PauseStopsTheGameAndResumeGoesOn()
        {
            var s = Playing("Ravi"); var hero = Level(s).Hero; float x = hero.X; s.Pause(); Assert.That(s.ScreenId, Is.EqualTo("pause")); Run(s, 60, new Intent { X = 1 }); Assert.That(hero.X, Is.EqualTo(x));
            Pick(s, "SAVE GAME"); s.Menu(new MenuInput { Back = true }); Assert.That(s.ScreenId, Is.EqualTo("pause")); s.Menu(new MenuInput { Back = true }); Assert.That(s.MenuOpen, Is.False); Run(s, 60, new Intent { X = 1 }); Assert.That(hero.X, Is.GreaterThan(x));
        }

        [Test] public void ASavedLevelComesBackAsItWas()
        {
            var store = new TextStore(); var s = Playing("Ravi", store); var w = Level(s); var robot = new Robot(); for (int i = 0; i < 60 * 120 && w.Signals.Count == 0; i++) s.Step(robot.Think(s.Game)); Assert.That(w.Signals, Is.Not.Empty); Run(s, 120);
            s.G.Gems = 17; s.G.Food = 4; s.G.Strength = 3; float x = w.Hero.FirmX, y = w.Hero.FirmY; string[] Things(PlatformStage p) => p.Entities.Where(e => !(e is Foe)).Select(e => $"{e.Data.type} {e.Data.x} {e.Data.y} {e.On}").OrderBy(t => t).ToArray(); var before = Things(w);
            s.Pause(); Pick(s, "SAVE GAME"); Pick(s, "SLOT 2"); Assert.That(s.Notice, Is.EqualTo("GAME SAVED"));

            s = New(store); Start(s); Press(s); Pick(s, "LOAD GAME"); Pick(s, "SLOT 2"); Assert.That(s.MenuOpen, Is.False); var again = Level(s); Assert.That(again, Is.Not.SameAs(w)); Assert.That((again.Hero.X, again.Hero.Y), Is.EqualTo((x, y))); Assert.That((s.G.Gems, s.G.Food, s.G.Strength), Is.EqualTo((17, 4, 3)));
            Assert.That(Things(again), Is.EqualTo(before)); Assert.That(again.Signals, Is.EquivalentTo(w.Signals)); Run(s, 30, new Intent { X = 1 }); Assert.That(again.Hero.X, Is.Not.EqualTo(x), "he can move at once");
        }
        [Test] public void AFullSlotAsksFirst()
        {
            var s = Playing("Ravi"); s.Pause(); Pick(s, "SAVE GAME"); Pick(s, "SLOT 1"); s.G.Gems = 9; Pick(s, "SLOT 1"); Assert.That(s.ScreenId, Is.EqualTo("replace")); Pick(s, "NO"); Assert.That(s.Player.Save(1).gems, Is.EqualTo(0)); Pick(s, "SLOT 1"); Pick(s, "YES"); Assert.That(s.Player.Save(1).gems, Is.EqualTo(9)); Assert.That(s.ScreenId, Is.EqualTo("save"));
        }
        [Test] public void EveryNewStageIsSavedByItself()
        {
            var store = new TextStore(); var s = Playing("Ravi", store); Assert.That(s.Player.Save(0).level, Is.EqualTo("sumeru_shrine")); Level(s).Finish(); Run(s, 2); s = New(store); Start(s); Press(s); Pick(s, "CONTINUE"); Assert.That(Level(s).Level.id, Is.EqualTo("kadali_forest"));
        }
        [Test] public void AFlightContinuesWhereItWas() { var s = Playing("Ravi"); s.Game.GoTo(0, 4); var f = (FlightStage)s.Game.Stage; f.Progress = .5f; s.SaveTo(1); s.Load(s.Player.Save(1)); Assert.That(((FlightStage)s.Game.Stage).Progress, Is.EqualTo(.5f)); }
        [Test] public void AnOldSaveFindsAStageThatMoved() { var s = Playing("Ravi"); s.SaveTo(1); s.Content.Chapters[0].stages.Insert(1, new StageData { type = "story", lines = { "New." } }); s.Load(s.Player.Save(1)); Assert.That(Level(s).Level.id, Is.EqualTo("sumeru_shrine")); }
        [Test] public void AFullDiskIsReportedAndKeepsTheOldSave() { var store = new TextStore(); var s = Playing("Ravi", store); s.SaveTo(1); s.G.Gems = 9; store.Full = true; Assert.That(s.SaveTo(1), Is.False); Assert.That(s.Notice, Is.EqualTo(s.Data.texts.saveFailed)); Assert.That(s.Player.Save(1).gems, Is.EqualTo(0)); }
        [Test] public void LeavingGoesToTheMainMenuAndSaves() { var s = Playing("Ravi"); s.G.Gems = 5; s.Pause(); Pick(s, "MAIN MENU"); Assert.That(s.ScreenId, Is.EqualTo("main")); Assert.That(s.Game.Stage.IsFront); Pick(s, "CONTINUE"); Assert.That(s.G.Gems, Is.EqualTo(5)); }

        [Test] public void TheNameHanumanUnlocksGodMode([Values("hanuman", "HANUMAN", "HaNuMan", " Hanuman ")] string name)
        {
            var s = Named(name); Assert.That(s.Banner.Showing); Assert.That(s.Banner.Title, Is.EqualTo("GOD MODE UNLOCKED")); Assert.That(s.Banner.Lines, Has.Some.EqualTo("3X DAMAGE")); Assert.That(s.G.HeroDamage, Is.EqualTo(3)); Assert.That(s.G.Harm(1), Is.False); Assert.That(s.G.Strength, Is.EqualTo(s.Content.Hero.strength)); Run(s, 60 * 6); Assert.That(s.Banner.Showing, Is.False);
        }
        [Test] public void OtherNamesDoNot([Values("Ravi", "hanuman2", "hanu man")] string name) { var s = Named(name); Assert.That(s.Banner.Showing, Is.False); Assert.That(s.G.HeroDamage, Is.EqualTo(1)); Assert.That(s.G.Harm(1)); Assert.That(s.G.Strength, Is.EqualTo(s.Content.Hero.strength - 1)); }
        [Test] public void ChangingPlayerTakesThePowerAway() { var store = new TextStore(); Named("Ravi", store); var s = Named("Hanuman", store); Pick(s, "CHANGE PLAYER"); Pick(s, "Ravi"); Assert.That(s.G.HeroDamage, Is.EqualTo(1)); }
        [Test] public void PowersComeFromTheirFile()
        {
            var c = new TestContent(); c.Extra["Config/powers.json"] = "{\"powers\":[{\"id\":\"wind\",\"names\":[\"Vayu\"],\"damageTaken\":0.5,\"damageDealt\":7,\"title\":\"WIND, {name}\",\"lines\":[\"{damage} TIMES\"]}]}"; var db = ContentBuilder.Build(c);
            var s = Named("vayu", null, db); Assert.That(s.Banner.Title, Is.EqualTo("WIND, vayu")); Assert.That(s.Banner.Lines[0], Is.EqualTo("7 TIMES")); Assert.That(s.G.HeroDamage, Is.EqualTo(7)); s.G.Harm(4); Assert.That(s.G.Strength, Is.EqualTo(db.Hero.strength - 2)); Assert.That(Named("hanuman", null, db).G.HeroDamage, Is.EqualTo(1));
        }
        [Test] public void InGodModeNothingHurts()
        {
            var s = Playing("hanuman"); var w = Level(s); int full = s.G.Strength; w.Hero.Safe = 0; w.Hero.Hurt(w, 1, 1); Assert.That(w.Hero.Safe, Is.EqualTo(0)); s.Game.GoTo(0, 4); ((FlightStage)s.Game.Stage).Heat = .999f; Run(s, 60 * 20); Assert.That(s.G.Strength, Is.EqualTo(full));
        }
        [Test] public void InGodModeOneStoneDefeatsABoar()
        {
            int Stones(string name) { var db = TestContent.Load(); var s = Playing(name, null, db); var w = Level(s); var foe = new Foe(db.Foes["boar"], db); int n = 0; while (!foe.Defeated) { foe.Struck(w, new Shot { X = foe.X, Y = foe.CenterY, Vx = 1, Damage = s.G.HeroDamage }); n++; } return n; }
            Assert.That(Stones("Ravi"), Is.EqualTo(2)); Assert.That(Stones("hanuman"), Is.EqualTo(1));
        }
        [Test] public void TheChapterCanBeFinishedInGodMode()
        {
            var s = Playing("hanuman"); var robot = new Robot(); int last = s.Content.Chapters[0].stages.Count - 1; for (int i = 0; i < 60 * 600 && s.Game.Index != last; i++) { s.Step(robot.Think(s.Game)); Assert.That(robot.Stuck, Is.LessThan(60 * 30), $"stuck on the way to stop {robot.Next}, at {(s.Game.Stage is PlatformStage p ? $"{p.Hero.X / 32:0.0}, {p.Hero.Y / 32:0.0}" : "")}"); } Assert.That(s.Game.Index, Is.EqualTo(last)); Assert.That(s.CanSave, Is.False);
        }
        [Test] public void EveryScreenDraws()
        {
            var s = Playing("hanuman"); foreach (var m in s.Data.screens) { s.Switch(m.id); var f = new Frame(s.Content); int plain = f.Sprites.Count; s.Draw(f); Assert.That(f.Sprites.Count, Is.GreaterThan(plain + 20), m.id); foreach (var c in f.Sprites.Where(q => q.Sheet.name == "font")) Assert.That(c.X >= 0 && c.X + c.W <= Frame.Width && c.Y >= 0 && c.Y + c.H <= Frame.Height, $"text leaves the screen in {m.id}"); }
        }
        [Test] public void MenuMistakesAreReported() { var db = TestContent.Load(); db.Menu.screens[0].items.Add(new MenuEntry { action = "dance" }); db.Powers.powers[0].sound = "gong"; db.Menu.screens.RemoveAll(m => m.id == "save"); string all = string.Join("\n", ContentCheck.Run(db)); Assert.That(all, Does.Contain("dance")); Assert.That(all, Does.Contain("gong")); Assert.That(all, Does.Contain("'save'")); }
    }
}
