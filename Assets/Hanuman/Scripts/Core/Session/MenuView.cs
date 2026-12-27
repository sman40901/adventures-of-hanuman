using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>Draws the open menu screen as a carved panel. Only the look is decided here; what stands in it comes from the session.</summary>
    public sealed class MenuView
    {
        const int Row = 20, MaxRows = 8; float time;
        public void Step(float dt) => time += dt;

        public void Draw(Frame f, Session s)
        {
            var screen = s.Screen; var rows = s.Rows(); int shown = Math.Min(rows.Count, MaxRows), first = MathX.Clamp(s.At - MaxRows / 2, 0, Math.Max(0, rows.Count - MaxRows)); string title = s.Named(screen.title), hint = s.Notice.Length > 0 ? s.Notice : s.Named(screen.hint);
            float w = Math.Max(240, Frame.TextWidth(title, 32) + 48); foreach (var r in rows) w = Math.Max(w, Frame.TextWidth(r.Text) + 64); w = Math.Min(w, Frame.Width - 16); int body = s.Typing ? 48 : shown * Row; float h = 58 + body + (hint.Length > 0 ? 24 : 6), x = MathX.Round((Frame.Width - w) / 2), y = MathX.Round((Frame.Height - h) / 2) + (s.Game.Stage.IsFront ? 46 : 0); y = Math.Min(y, Frame.Height - h - 8);
            f.Rect(0, 0, Frame.Width, Frame.Height, 0x080410, .55f); Panel(f, x, y, w, h); f.Text(title, 320, y + 12, 0xffe9b0, .5f, 32); f.Rect(x + 16, y + 46, w - 32, 1, 0xa86a28); y += 54;
            if (s.Typing) Name(f, s, y);
            for (int i = 0; i < shown && !s.Typing; i++)
            {
                var r = rows[first + i]; bool on = first + i == s.At && r.Enabled; float ry = y + i * Row; if (on) { f.Rect(x + 12, ry - 1, w - 24, Row - 2, 0xa83c10, .75f); f.Rect(x + 12, ry - 1, w - 24, 1, 0xffc038); f.Text(">", x + 18 + MathX.Round(MathX.Sin(time * 6)), ry, 0xffd040); }
                f.Text(r.Text, 320, ry, on ? 0xffffff : r.Enabled ? 0xe0c898 : 0x6c6070, .5f);
            }
            if (first > 0) f.Text("^", x + w - 24, y, 0xffd040); if (first + shown < rows.Count) f.Text("v", x + w - 24, y + (shown - 1) * Row, 0xffd040);
            if (hint.Length > 0) f.Text(hint, 320, y + body + 4, s.Notice.Length > 0 ? 0xffd040 : 0xa89080, .5f);
        }
        void Name(Frame f, Session s, float y)
        {
            float w = Math.Max(200, Frame.TextWidth("M", 32) * (s.Data.nameLength + 1) + 12), x = 320 - w / 2; f.Rect(x, y, w, 36, 0x1c1020); f.Rect(x, y, w, 1, 0x0c050e); f.Rect(x, y + 35, w, 1, 0xa86a28);
            f.Text(s.TypedName, 320, y + 2, 0xffffff, .5f, 32); if (time % 1 < .6f) f.Rect(320 + Frame.TextWidth(s.TypedName, 32) / 2 + 2, y + 6, 2, 24, 0xffd040);
        }
        static void Panel(Frame f, float x, float y, float w, float h)
        {
            f.Rect(x - 4, y - 4, w + 8, h + 8, 0x0c050e, .8f); f.Rect(x, y, w, h, 0x848e9e); f.Rect(x + 1, y + 1, w - 1, h - 1, 0x3c4050); f.Rect(x + 2, y + 2, w - 4, h - 4, 0x241a2c);
            foreach (float cx in new[] { x + 6, x + w - 10 }) foreach (float cy in new[] { y + 6, y + h - 10 }) { f.Rect(cx, cy, 4, 4, 0xa86a28); f.Rect(cx, cy, 3, 1, 0xffd890); }
        }
    }

    /// <summary>The wide sign across the screen when something is unlocked.</summary>
    public sealed class Banner
    {
        PowerData power; string title = ""; readonly List<string> lines = new List<string>(); float age; public bool Showing => power != null; public string Title => title; public IReadOnlyList<string> Lines => lines;
        public void Show(PowerData p, string name) { power = p; age = 0; title = p.Fill(p.title, name); lines.Clear(); foreach (var l in p.lines) lines.Add(p.Fill(l, name)); }
        public void Step(float dt) { if (power == null) return; age += dt; if (age > power.seconds) power = null; }
        public void Draw(Frame f)
        {
            if (power == null) return; float show = MathX.Ease(MathX.Clamp(Math.Min(age, power.seconds - age) * 4)), h = 46 + lines.Count * 16, y = MathX.Lerp(-h - 4, 14, show); int c = power.Rgb;
            f.Rect(0, y, Frame.Width, h, 0x0c050e, .92f); f.Rect(0, y, Frame.Width, 2, c); f.Rect(0, y + h - 2, Frame.Width, 2, c); f.Glow(320, y + h / 2, 200, c, .22f + MathX.Sin(age * 5) * .06f);
            f.Text(title, 320, y + 6, c, .5f, 32); for (int i = 0; i < lines.Count; i++) f.Text(lines[i], 320, y + 38 + i * 16, 0xffffff, .5f);
        }
    }
}
