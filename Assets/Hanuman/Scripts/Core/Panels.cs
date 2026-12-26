using System;

namespace Hanuman.Core
{
    /// <summary>Shows strength, messages and treasure. Subclass it, give it a name and write that name as "panel" in Config/game.json or in a look.</summary>
    public abstract class Panel
    {
        /// <summary>How many pixels at the bottom of the screen it covers. Levels stay above it.</summary>
        public abstract int Height { get; }
        public abstract void Draw(Frame f, GameContext g, Stage stage);

        /// <summary>Writes the current message letter by letter on up to two lines, middle on y.</summary>
        protected static void Message(Frame f, GameContext g, float x, float y, float width, float align = 0)
        {
            int shown = (int)((g.Time - g.MessageTime) * 48), line = 0; string row = ""; bool two = Frame.TextWidth(g.Message) > width;
            void Flush() { if (line < 2) { string t = row.Substring(0, Math.Max(0, Math.Min(row.Length, shown))); f.Text(t, align > 0 ? x - Frame.TextWidth(row) * align : x, two ? y - 8 + line * 15 : y, 0xffe9b0); shown -= row.Length; } line++; }
            foreach (var word in g.Message.Split(' ')) { string n = row.Length == 0 ? word : row + " " + word; if (Frame.TextWidth(n) > width) { Flush(); row = word; } else row = n; } Flush();
        }
        protected static void Bar(Frame f, float x, float y, float width, float full, int dark, int light, int h = 6) { f.Rect(x, y, width * full, h, dark); f.Rect(x, y, width * full, h / 3, light); }
    }

    /// <summary>The carved iron panel along the bottom, in the manner of the old arcade games.</summary>
    [Named("stone")] public sealed class StonePanel : Panel
    {
        public override int Height => 44;
        public override void Draw(Frame f, GameContext g, Stage stage)
        {
            f.Sprite("hud", "panel", 0, 316); f.Light(320, 300, 420, .7f, .62f, .55f, 130); f.Light(60, 290, 160, .6f, .5f, .4f, 50);
            int max = g.Content.Hero.strength, w = 132 / max; for (int i = 0; i < max; i++) { int x = 16 + i * w; bool on = i < g.Strength; f.Rect(x, 327, w - 1, 7, on ? 0xa83c10 : 0x1c1020); if (on) { f.Rect(x, 327, w - 1, 3, g.Strength < 3 ? 0xff5a50 : 0xffc038); f.Rect(x, 327, w - 1, 1, 0xfff4a0); } }
            float m = stage.Meter(out int dark, out int light); if (m >= 0) Bar(f, 16, 344, 132, m, dark, light); Message(f, g, 170, 329, 288);
            if (g.Bag.Count > 0) f.Sprite("items", g.Bag[g.Bag.Count - 1], 497, 338);
            f.Sprite("items", "gem", 534, 338); f.Text(g.Gems.ToString(), 546, 329); f.Sprite("items", "mango", 586, 341); f.Text(g.Food.ToString(), 600, 329);
        }
    }

    /// <summary>No panel at all, only small signs over the picture. Leaves the whole screen to the scenery.</summary>
    [Named("slim")] public sealed class SlimPanel : Panel
    {
        public override int Height => 0;
        public override void Draw(Frame f, GameContext g, Stage stage)
        {
            int max = g.Content.Hero.strength; f.Rect(10, 10, max * 16 + 3, 9, 0x0c050e, .7f); for (int i = 0; i < g.Strength; i++) { f.Rect(12 + i * 16, 12, 15, 5, 0xa83c10); f.Rect(12 + i * 16, 12, 15, 2, g.Strength < 3 ? 0xff5a50 : 0xffc038); }
            float m = stage.Meter(out int dark, out int light); if (m >= 0) { f.Rect(10, 21, max * 16 + 3, 7, 0x0c050e, .7f); Bar(f, 12, 22, max * 16 - 1, m, dark, light, 5); }
            f.Sprite("items", "gem", 548, 18); f.Text(g.Gems.ToString(), 560, 9); f.Sprite("items", "mango", 596, 21); f.Text(g.Food.ToString(), 610, 9); if (g.Bag.Count > 0) f.Sprite("items", g.Bag[g.Bag.Count - 1], 516, 18);
            if (g.Message.Length > 0 && g.Time - g.MessageTime < 7) { bool two = Frame.TextWidth(g.Message) > 440; f.Rect(92, two ? 316 : 324, 456, two ? 36 : 22, 0x0c050e, .6f); Message(f, g, 320, 326, 440, .5f); }
        }
    }
}
