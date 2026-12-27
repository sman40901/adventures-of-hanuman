using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hanuman.Core
{
    /// <summary>One line on the screen.</summary>
    public sealed class MenuRow { public string Text; public bool Enabled = true; public Action Run; }

    /// <summary>What a menu line does. Subclass it, name it with [Named("...")] and use the name as "action" in Config/menu.json.</summary>
    public abstract class MenuAction
    {
        protected virtual bool Shown(Session s) => true;
        /// <summary>Lines that are not enabled are grey and skipped.</summary>
        protected virtual bool Enabled(Session s) => true;
        protected virtual void Run(Session s) { }
        /// <summary>Most actions are one line. Lists, such as the saved games, give several.</summary>
        public virtual IEnumerable<MenuRow> Rows(Session s, MenuEntry item) { if (Shown(s)) yield return new MenuRow { Text = s.Named(item.text), Enabled = Enabled(s), Run = () => Run(s) }; }

        protected static string Describe(Session s, SaveData save, int slot)
        {
            var t = s.Data.texts; string name = slot == 0 ? t.autosave : t.slot.Replace("{slot}", slot.ToString()); if (save == null) return name + "   " + t.empty;
            string when = DateTime.TryParse(save.savedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d) ? d.ToLocalTime().ToString(t.date, CultureInfo.InvariantCulture) : "";
            return $"{name}   {save.place}   {t.minutes.Replace("{minutes}", ((int)(save.playTime / 60)).ToString())}   {when}";
        }
    }

    [Named("resume")] public sealed class ResumeAction : MenuAction { protected override void Run(Session s) => s.Close(); }
    [Named("back")] public sealed class BackAction : MenuAction { protected override void Run(Session s) => s.Back(); }
    /// <summary>Agrees to the question that opened this screen.</summary>
    [Named("yes")] public sealed class YesAction : MenuAction { protected override void Run(Session s) => s.Agree(); }
    [Named("quit")] public sealed class QuitAction : MenuAction { protected override void Run(Session s) => s.Quit(); }
    [Named("main_menu")] public sealed class MainMenuAction : MenuAction { protected override void Run(Session s) => s.Leave(); }

    /// <summary>Goes on from the newest save. Not shown before there is one.</summary>
    [Named("continue")] public sealed class ContinueAction : MenuAction { protected override bool Shown(Session s) => s.Player?.Newest != null; protected override void Run(Session s) => s.Load(s.Player.Newest); }
    [Named("new_game")] public sealed class NewGameAction : MenuAction { protected override void Run(Session s) { if (s.Player?.Save(0) != null) s.Ask(Session.RestartScreen, s.NewGame); else s.NewGame(); } }

    [Named("open_save")] public sealed class OpenSaveAction : MenuAction { protected override bool Enabled(Session s) => s.CanSave; protected override void Run(Session s) => s.Show("save"); }
    [Named("open_load")] public sealed class OpenLoadAction : MenuAction { protected override bool Enabled(Session s) => s.Player?.Newest != null; protected override void Run(Session s) => s.Show("load"); }
    [Named("save_slots")] public sealed class SaveSlotsAction : MenuAction
    {
        public override IEnumerable<MenuRow> Rows(Session s, MenuEntry item)
        {
            for (int i = 1; i <= s.Data.slots; i++) { int slot = i; var old = s.Player?.Save(slot); void Save() { if (s.SaveTo(slot)) s.Say(s.Data.texts.saved); } yield return new MenuRow { Text = Describe(s, old, slot), Enabled = s.CanSave, Run = () => { if (old != null) s.Ask(Session.ReplaceScreen, Save); else Save(); } }; }
        }
    }
    [Named("load_slots")] public sealed class LoadSlotsAction : MenuAction
    {
        public override IEnumerable<MenuRow> Rows(Session s, MenuEntry item) { for (int i = 0; i <= s.Data.slots; i++) { var save = s.Player?.Save(i); if (i > 0 || save != null) yield return new MenuRow { Text = Describe(s, save, i), Enabled = save != null, Run = () => s.Load(save) }; } }
    }

    [Named("players")] public sealed class PlayersAction : MenuAction { public override IEnumerable<MenuRow> Rows(Session s, MenuEntry item) { foreach (var p in s.Players) yield return new MenuRow { Text = p.name, Run = () => s.Choose(p) }; } }
    [Named("new_player")] public sealed class NewPlayerAction : MenuAction { protected override void Run(Session s) => s.Show(Session.NameScreen); }
    [Named("change_player")] public sealed class ChangePlayerAction : MenuAction { protected override void Run(Session s) => s.Show(Session.PlayersScreen); }
}
