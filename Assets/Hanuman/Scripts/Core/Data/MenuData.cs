using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>Config/powers.json: special abilities that a player name unlocks.</summary>
    [Serializable] public class PowersData
    {
        public List<PowerData> powers = new List<PowerData>();
        /// <summary>The power a name unlocks, or null. Capitals and spaces around the name do not matter.</summary>
        public PowerData For(string name) { name = (name ?? "").Trim(); return powers.Find(p => p.names.Exists(n => string.Equals((n ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase))); }
    }
    /// <summary>One power. In the texts, {damage} becomes damageDealt and {name} the player's name.</summary>
    [Serializable] public class PowerData
    {
        public string id = ""; public List<string> names = new List<string>();
        /// <summary>How much of the usual harm reaches Hanuman (0 is none), and how many times the usual harm he does.</summary>
        public float damageTaken = 1, damageDealt = 1;
        /// <summary>The banner shown when it is unlocked, and the small sign that stays on screen. Leave empty to show nothing.</summary>
        public string title = "", badge = "", sound = "", colour = "ffd040"; public List<string> lines = new List<string>(); public float seconds = 5;
        public string Fill(string text, string name) => (text ?? "").Replace("{damage}", damageDealt.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)).Replace("{name}", name ?? "");
        public int Rgb => int.TryParse(colour, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out int c) ? c : 0xffd040;
    }

    /// <summary>Config/menu.json: every menu screen, its lines and all texts.</summary>
    [Serializable] public class MenuData
    {
        /// <summary>How many games a player can save by hand, how long a name can be, and whether the game also saves by itself.</summary>
        public int slots = 3, nameLength = 14; public bool autosave = true;
        public string moveSound = "", chooseSound = "";
        public List<MenuScreen> screens = new List<MenuScreen>(); public MenuTexts texts = new MenuTexts();
        public MenuScreen Screen(string id) => screens.Find(s => s.id == id);
    }
    /// <summary>One screen. In title and hint, {name} becomes the player's name.</summary>
    [Serializable] public class MenuScreen { public string id, title = "", hint = ""; public List<MenuEntry> items = new List<MenuEntry>(); }
    /// <summary>One line of a screen. "action" names a MenuAction class, "text" is what the player reads.</summary>
    [Serializable] public class MenuEntry { public string action, text = ""; }
    [Serializable] public class MenuTexts
    {
        public string slot = "SLOT {slot}", autosave = "AUTO", empty = "EMPTY", minutes = "{minutes} MIN";
        public string saved = "GAME SAVED", saveFailed = "THE GAME COULD NOT BE SAVED", nameEmpty = "PLEASE ENTER A NAME", nameKnown = "WELCOME BACK, {name}";
        /// <summary>How dates are written, in the letters .NET uses.</summary>
        public string date = "d MMM HH:mm";
    }
}
