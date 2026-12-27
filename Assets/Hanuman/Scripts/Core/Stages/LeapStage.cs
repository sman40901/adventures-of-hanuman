namespace Hanuman.Core
{
    /// <summary>Hanuman at the end of a level sees the sun and jumps at it. "level" is the level just played.</summary>
    [Named("leap")]
    public sealed class LeapStage : PlatformStage
    {
        bool leapt;
        // A short scene: it simply plays again.
        public override void Remember(StageSave s) { } public override void Restore(StageSave s) { }
        protected override void Enter()
        {
            base.Enter(); while (Entities.RemoveAll(e => e is Foe || e is Pickup) > 0) { } leapt = false; var exit = Level.entities.Find(e => e.type == "exit");
            Hero.X = exit.x * Tile.Size + 16; Hero.Y = (exit.y + 1) * Tile.Size; CamX = MathX.Clamp(Hero.X - 280, 0, Map.W * Tile.Size - Frame.Width); CamY = MathX.Clamp(Hero.Y - 190, 0, Map.H * Tile.Size - G.PlayHeight); if (Data.lines.Count > 0) G.Say(Data.lines[0]);
        }
        public override void Step(Intent input, float dt)
        {
            CamX = MathX.Follow(CamX, Map.W * Tile.Size - Frame.Width, 2, dt); if (input.Any && Time > 1 && Time < 6.2f) Time = 6.2f;
            if (Time > 2.8f && Time < 5.6f && Data.lines.Count > 1) G.Say(Data.lines[1]);
            if (Time > 6.2f && !leapt) { leapt = true; G.Shake = .6f; G.Play("leap"); G.Burst(Hero.X, Hero.Y, 40, GameContext.Dust, 230); }
            if (leapt) { Hero.X += 200 * dt; Hero.Y -= (150 + (Time - 6.2f) * 260) * dt; } Done = Time > 7.9f;
        }
        public override void Draw(Frame f) { base.Draw(f); f.Fade = MathX.Clamp((Time - 7.2f) * 2); }
        protected override void DrawHero(Frame f, int cx, int cy) { if (leapt) f.Clip(G.Content.Hero.sheet, "fly", G.Time, Hero.X - cx, Hero.Y - cy); else base.DrawHero(f, cx, cy); }
    }
}
