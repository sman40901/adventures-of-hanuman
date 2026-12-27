using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hanuman.Core
{
    /// <summary>What the player does in a menu during one screen frame. Typed holds letters and is only looked at while a name is entered.</summary>
    public struct MenuInput { public int X, Y; public bool Confirm, Back, Erase; public string Typed; }

    /// <summary>
    /// Everything around the game itself: who is playing, the menus, saving and loading, and the power a name unlocks.
    /// It owns the GameFlow. Call Step at the fixed rate and Menu once per screen frame while MenuOpen, then Draw.
    /// </summary>
    public sealed class Session
    {
        public const string PlayersScreen = "players", NameScreen = "name", MainScreen = "main", PauseScreen = "pause", ReplaceScreen = "replace", RestartScreen = "restart";
        public static readonly string[] NeededScreens = { PlayersScreen, NameScreen, MainScreen, PauseScreen, ReplaceScreen, RestartScreen };

        public readonly GameFlow Game; public GameContext G => Game.G; public ContentDb Content => G.Content; public MenuData Data => Content.Menu;
        readonly IProfileStore store; public readonly List<ProfileData> Players = new List<ProfileData>(); public ProfileData Player { get; private set; }
        /// <summary>Set when the player chose to leave the game. Whoever runs the session then closes it.</summary>
        public bool QuitAsked { get; private set; }
        /// <summary>The last thing that went wrong with a file, for the log. The game itself goes on.</summary>
        public string Problem { get; private set; }

        sealed class Open { public MenuScreen Screen; public int At; }
        readonly List<Open> screens = new List<Open>(); Action agreed; readonly MenuView view = new MenuView(); readonly Banner banner = new Banner(); Stage seen;
        public bool MenuOpen => screens.Count > 0; Open Top => screens[screens.Count - 1];
        public string ScreenId => MenuOpen ? Top.Screen.id : ""; public bool Typing => ScreenId == NameScreen; public string TypedName { get; private set; } = "";
        public Banner Banner => banner; public string Notice { get; private set; } = ""; float noticeTime;

        public Session(ContentDb content, IProfileStore profiles, int seed = 1)
        {
            store = profiles; Game = new GameFlow(content, seed); seen = Game.Stage;
            try { Players.AddRange(store.All()); } catch (Exception e) { Problem = e.Message; }
            Players.Sort((a, b) => string.CompareOrdinal(b.lastPlayed, a.lastPlayed));
        }

        // ---- running ----

        public void Step(Intent input)
        {
            if (MenuOpen && !Game.Stage.IsFront) return;
            if (Game.Stage.IsFront) { bool start = !MenuOpen && input.Any && Game.Stage.Time > .3f; Game.Step(default); if (start) { Show(Player != null ? MainScreen : Players.Count > 0 ? PlayersScreen : NameScreen); Sound(Data.chooseSound); } return; }
            Game.Step(input); if (Game.Stage == seen) return; seen = Game.Stage; if (Data.autosave) Autosave();
        }
        /// <summary>Moves what does not stand still in a pause: the banner and the notices.</summary>
        public void Tick(float dt) { banner.Step(dt); noticeTime -= dt; if (noticeTime <= 0) Notice = ""; view.Step(dt); }

        public void Pause() { if (MenuOpen || Game.Stage.IsFront) return; Show(PauseScreen); }
        public void Draw(Frame f)
        {
            G.MenuOpen = MenuOpen; Game.Draw(f); if (G.Power.badge.Length > 0 && !MenuOpen && Game.Stage.ShowPanel && !banner.Showing) { string b = G.Power.Fill(G.Power.badge, Player?.name); float w = Frame.TextWidth(b) + 16; f.Rect(320 - w / 2, 4, w, 18, 0x0c050e, .75f); f.Text(b, 320, 5, G.Power.Rgb, .5f); }
            if (MenuOpen) { f.Tint = Vec3.One; f.Fade = f.Flash = f.ShakeX = f.ShakeY = 0; view.Draw(f, this); } banner.Draw(f);
        }

        // ---- menus ----

        public void Show(string id) { var s = Data.Screen(id) ?? throw new ContentException($"Config/menu.json has no screen '{id}'"); if (id == NameScreen) TypedName = ""; screens.Add(new Open { Screen = s }); Top.At = Next(-1, 1); }
        /// <summary>Back to the screen before, or out of the menu.</summary>
        public void Back() { if (MenuOpen) screens.RemoveAt(screens.Count - 1); if (MenuOpen) Top.At = Next(Top.At - 1, 1); }
        public void Close() { screens.Clear(); agreed = null; }
        /// <summary>Closes all screens and opens this one.</summary>
        public void Switch(string id) { Close(); Show(id); }
        /// <summary>Opens a yes or no screen. The action runs if the player agrees.</summary>
        public void Ask(string id, Action yes) { agreed = yes; Show(id); }
        public void Agree() { var a = agreed; agreed = null; Back(); a?.Invoke(); }
        public void Say(string text) { Notice = Named(text); noticeTime = 3; }
        public string Named(string text) => (text ?? "").Replace("{name}", Player?.name ?? "");
        public MenuScreen Screen => MenuOpen ? Top.Screen : null; public int At => MenuOpen ? Top.At : 0;
        void Sound(string id) { if (!string.IsNullOrEmpty(id)) G.Play(id); }

        /// <summary>The lines of the open screen as they are now.</summary>
        public List<MenuRow> Rows() { var rows = new List<MenuRow>(); if (MenuOpen) foreach (var i in Top.Screen.items) rows.AddRange(Registry.Actions.Make(i.action).Rows(this, i)); return rows; }
        // The next line that can be chosen, going round at the ends.
        int Next(int from, int step) { var rows = Rows(); for (int k = 1; k <= rows.Count; k++) { int i = MathX.Mod(from + step * k, rows.Count); if (rows[i].Enabled) return i; } return 0; }

        public void Menu(MenuInput i)
        {
            if (!MenuOpen) return; if (i.Back) { Sound(Data.moveSound); Back(); return; } if (Typing) { TypeName(i); return; }
            if (i.Y != 0) { Top.At = Next(Top.At, i.Y); Sound(Data.moveSound); } if (!i.Confirm) return;
            var rows = Rows(); if (Top.At < rows.Count && rows[Top.At].Enabled) { Sound(Data.chooseSound); rows[Top.At].Run(); }
        }

        // Only what the font can show.
        bool Writable(char c) => c == ' ' || c > ' ' && Content.Sheet("font").Frame("f16_" + (int)c) != null;
        void TypeName(MenuInput i)
        {
            foreach (char c in i.Typed ?? "") if (c == '\b') Erase(); else if (TypedName.Length < Data.nameLength && Writable(c)) TypedName += c;
            // Without a keyboard: up and down change the last letter, right adds one, left takes one away.
            if (i.Erase || i.X < 0) Erase(); if (i.X > 0 && TypedName.Length < Data.nameLength) TypedName += 'A';
            if (i.Y != 0) { const string all = "ABCDEFGHIJKLMNOPQRSTUVWXYZ 0123456789"; int at = TypedName.Length == 0 ? (i.Y > 0 ? -1 : 0) : all.IndexOf(char.ToUpperInvariant(TypedName[TypedName.Length - 1])); Erase(); TypedName += all[MathX.Mod(at + i.Y, all.Length)]; }
            if (i.Confirm) Create(TypedName);
        }
        void Erase() { if (TypedName.Length > 0) TypedName = TypedName.Substring(0, TypedName.Length - 1); }

        // ---- players ----

        static string Now() => DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        /// <summary>Makes a new player and opens the main menu. A name that is already there opens that player.</summary>
        public bool Create(string name)
        {
            name = (name ?? "").Trim(); if (name.Length == 0) { Say(Data.texts.nameEmpty); return false; }
            var known = Players.Find(p => string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase)); if (known != null) { Choose(known); Say(Data.texts.nameKnown); return true; }
            var made = new ProfileData { id = Guid.NewGuid().ToString("N"), name = name }; Players.Add(made); Choose(made); return true;
        }
        public void Choose(ProfileData p)
        {
            Resume(p); p.lastPlayed = Now(); Write(); Players.Remove(p); Players.Insert(0, p); Switch(MainScreen);
            if (G.Power.title.Length > 0) { banner.Show(G.Power, p.name); Sound(G.Power.sound); }
        }
        /// <summary>Takes up a player without menus or banner, for example after the files were loaded again.</summary>
        public void Resume(ProfileData p) { Player = p; G.Power = Content.Powers.For(p?.name) ?? new PowerData(); }

        // ---- saving and loading ----

        public bool CanSave => Player != null && Game.Stage.CanSave;
        bool Write() { try { store.Write(Player); return true; } catch (Exception e) { Problem = e.Message; Say(Data.texts.saveFailed); return false; } }
        public void Autosave() { if (CanSave) SaveTo(0); }
        public bool SaveTo(int slot)
        {
            if (!CanSave) return false; var s = Game.Save(); s.slot = slot; s.savedAt = Now(); int at = Player.saves.FindIndex(o => o.slot == slot); var old = at < 0 ? null : Player.saves[at];
            if (at < 0) Player.saves.Add(s); else Player.saves[at] = s; Player.lastPlayed = s.savedAt; if (Write()) return true;
            // What the menu shows must match what is on disk.
            if (old == null) Player.saves.Remove(s); else Player.saves[at] = old; return false;
        }
        public void Load(SaveData s) { Game.Load(s); seen = Game.Stage; Close(); }
        public void NewGame() { Game.Begin(); seen = Game.Stage; Close(); if (Data.autosave) Autosave(); }
        public void Leave() { if (Data.autosave) Autosave(); Close(); Game.GoTo(0, 0); seen = Game.Stage; if (Game.Stage.IsFront && Player != null) Show(MainScreen); }
        public void Quit() { if (Data.autosave) Autosave(); QuitAsked = true; }
    }
}
