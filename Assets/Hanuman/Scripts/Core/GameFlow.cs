using System;

namespace Hanuman.Core
{
    /// <summary>
    /// The whole game from the outside: call Step with the player's intent at a fixed rate, then Draw.
    /// It plays the stages of each chapter in order and handles running out of strength.
    /// </summary>
    public sealed class GameFlow
    {
        public const float Dt = 1f / 60;
        public readonly GameContext G; public Stage Stage { get; private set; }
        public int Chapter { get; private set; } public int Index { get; private set; }
        public bool Resting => rest > 0; public bool Paused;
        float rest;

        public GameFlow(ContentDb content, int seed = 1) { G = new GameContext(content, seed); GoTo(0, 0); }

        public void GoTo(int chapter, int index)
        {
            var all = G.Content.Chapters; if (all.Count == 0) throw new ContentException("There is no chapter to play");
            if (chapter >= all.Count) chapter = 0; if (index >= all[chapter].stages.Count) { chapter = (chapter + 1) % all.Count; index = 0; }
            Chapter = chapter; Index = index; rest = 0; G.ClearSparks(); var d = all[chapter].stages[index];
            Stage = Registry.Stages.Make(d.type); if (!string.IsNullOrEmpty(d.music)) G.Music = d.music; Stage.Begin(G, d); G.Say(d.text);
        }

        public void Step(Intent input)
        {
            if (Paused) return; G.Step(Dt);
            if (rest > 0) { rest -= Dt; if (rest <= 0) { G.Strength = G.Content.Hero.strength; G.ClearSparks(); Stage.Retry(); } return; }
            Stage.Time += Dt; Stage.Step(input, Dt);
            if (G.Strength <= 0) rest = 2.2f; else if (Stage.Done) GoTo(Chapter, Index + 1);
        }

        public void Draw(Frame f)
        {
            f.Clear(); f.Time = G.Time % 600; f.Flash = G.Flash * (G.ReduceMotion ? .3f : 1);
            if (G.Shake > 0 && !G.ReduceMotion) { f.ShakeX = MathX.Round(G.Random(-7, 7) * G.Shake); f.ShakeY = MathX.Round(G.Random(-7, 7) * G.Shake); }
            Stage.Draw(f); if (Stage.ShowPanel) StatusPanel.Draw(f, G, Stage);
            if (Resting) { f.Tint = new Vec3(.35f, .3f, .45f); f.Text("CATCH YOUR BREATH, LITTLE ONE", 320, 130, 0xffffff, .5f, 32); }
            if (Paused) { f.Tint = new Vec3(.35f, .3f, .45f); f.Text("PAUSED", 320, 140, 0xffffff, .5f, 32); }
        }
    }

    /// <summary>One part of a chapter: a level, a flight, a cutscene, a title. Subclass it and give it a name to add a new kind.</summary>
    public abstract class Stage
    {
        protected GameContext G; protected StageData Data; public float Time; public bool Done { get; protected set; }
        public virtual bool ShowPanel => true;
        /// <summary>A second bar under strength: how full it is, its dark and light colours. Full below zero hides it.</summary>
        public virtual float Meter(out int dark, out int light) { dark = light = 0; return -1; }
        public void Begin(GameContext g, StageData data) { G = g; Data = data; Enter(); }
        protected virtual void Enter() { }
        public abstract void Step(Intent input, float dt);
        public abstract void Draw(Frame f);
        /// <summary>Called after the player ran out of strength and rested.</summary>
        public virtual void Retry() { Time = 0; Enter(); }
    }

    public static class StatusPanel
    {
        public static void Draw(Frame f, GameContext g, Stage stage)
        {
            f.Sprite("hud", "panel", 0, 316); f.Light(320, 300, 420, .7f, .62f, .55f, 130); f.Light(60, 290, 160, .6f, .5f, .4f, 50);
            int max = g.Content.Hero.strength, w = 132 / max; for (int i = 0; i < max; i++) { int x = 16 + i * w; bool on = i < g.Strength; f.Rect(x, 327, w - 1, 7, on ? 0xa83c10 : 0x1c1020); if (on) { f.Rect(x, 327, w - 1, 3, g.Strength < 3 ? 0xff5a50 : 0xffc038); f.Rect(x, 327, w - 1, 1, 0xfff4a0); } }
            float m = stage.Meter(out int dark, out int light); if (m >= 0) { f.Rect(16, 344, 132 * m, 6, dark); f.Rect(16, 344, 132 * m, 2, light); }
            int shown = (int)((g.Time - g.MessageTime) * 48), line = 0; string row = ""; var words = g.Message.Split(' '); bool two = Frame.TextWidth(g.Message) > 288;
            void Flush() { if (line < 2) { string t = row.Substring(0, Math.Max(0, Math.Min(row.Length, shown))); f.Text(t, 170, two ? 321 + line * 15 : 329, 0xffe9b0); shown -= row.Length; } line++; }
            foreach (var word in words) { string n = row.Length == 0 ? word : row + " " + word; if (Frame.TextWidth(n) > 288) { Flush(); row = word; } else row = n; } Flush();
            if (g.Bag.Count > 0) f.Sprite("items", g.Bag[g.Bag.Count - 1], 497, 338);
            f.Sprite("items", "gem", 534, 338); f.Text(g.Gems.ToString(), 546, 329); f.Sprite("items", "mango", 586, 341); f.Text(g.Food.ToString(), 600, 329);
        }
    }
}
