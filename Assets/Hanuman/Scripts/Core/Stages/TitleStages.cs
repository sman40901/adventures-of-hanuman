namespace Hanuman.Core
{
    [Named("title")]
    public sealed class TitleStage : Stage
    {
        public override bool ShowPanel => false; public override bool IsFront => true; public override bool CanSave => false;
        protected override void Enter() => G.NewGame();
        public override void Step(Intent input, float dt) { if (input.Any && Time > .3f) Done = true; }
        public override void Draw(Frame f)
        {
            float t = G.Time; f.Ambient = new Vec3(.5f, .4f, .54f); f.Key = new Vec3(.8f, .5f, .3f); f.KeyDir = new Vec3(.7f, -.35f, .6f);
            f.Sky(Sky("sky_dawn")); f.Sun(456, 168, 84); if (!Layers(f)) { f.Layer("clouds_far", t * 5, 150); f.Layer("mountains_far", 330, 86); f.Layer("clouds_near", t * 11, 232); f.Layer("mountains_near", 520, 134); } EffectsBehind(f);
            for (int x = 0; x < 13; x++) for (int y = 0; y < 5; y++) { int top = x < 6 ? 0 : -1; Block(f, 250 + x * 32, 250 + (y + top) * 32, x, y, y == 0); }
            f.Shadow(400, 250, 34); f.Clip(G.Hero.sheet, "idle", t, 400, 250); f.Light(400 + MathX.Sin(t) * 60, 180, 150, .5f, .4f, .3f);
            f.Sprite("title", "logo", 24, 14); f.Sprite("title", "subtitle", 34, 112); float s = 260 + MathX.Sin(t * .8f) * 260; f.Light(s, 40, 240, 1.3f, 1.1f, .8f, 40); f.Light(s - 40, 130, 170, .8f, .8f, .9f, 34);
            if (G.MenuOpen) return; if (t % 1 < .7f) f.Text(G.Touch ? "TAP TO START" : "PRESS SPACE TO START", 34, 172, 0xffffff, 0, 32);
            f.Text(G.Touch ? "STICK to run and climb, JUMP, HIT to throw" : "ARROWS run and climb   SPACE jump   X throw", 34, 210, 0xffe9b0);
        }
        static void Block(Frame f, float x, float y, int i, int j, bool top) { f.Sprite("shrine_tiles", "floor_" + i % 4 + (j + 2) % 4, x, y); if (top) { f.Sprite("shrine_tiles", "top_moss_" + i % 4, x, y); f.Sprite("shrine_tiles", "grass_" + i * 5 % 8, x, y); } }
    }

    [Named("end")]
    public sealed class EndStage : Stage
    {
        public override bool ShowPanel => false; public override bool CanSave => false;
        protected override void Enter() { if (!G.MoreToCome) { G.Play("fruit"); return; } G.Flash = 1; G.Play("thunder"); }
        public override void Step(Intent input, float dt) { if (input.Any && Time > 1.2f) Done = true; }
        public override void Draw(Frame f)
        {
            float t = G.Time; f.Ambient = new Vec3(.3f, .28f, .5f); f.Key = new Vec3(.5f, .3f, .3f); f.KeyDir = new Vec3(0, .5f, .6f); f.Sky(Sky("sky_high")); f.Sun(320, 330, 90); if (!Layers(f)) f.Layer("clouds_near", t * 9, 210); EffectsBehind(f);
            if (!G.MoreToCome) { f.Ambient = new Vec3(.6f, .5f, .55f); f.Key = new Vec3(.8f, .5f, .3f); f.Glow(320, 330, 300, 0xffb050, .5f); }
            for (int i = 0; i < 6 && G.MoreToCome; i++) f.Sprite("clouds", "storm_" + i % 3, (i * 130 + 1560 - t * 14 % 780) % 780 - 70, 288 + i % 2 * 22);
            if (G.MoreToCome && t % 3 < .3f) { Lightning.Draw(f, 470, 0, 380, 220, (int)(t * 12), 2); f.Light(430, 100, 500, 1, 1.4f, 2.4f, 90); }
            var title = G.Content.Sheet("title"); if (!G.MoreToCome) f.Text("THE END", 320, 58, 0xffd040, .5f, 32); else f.Sprite("title", "tbc", 320 - title.Frame("tbc").w / title.scale / 2, 34); f.Light(320 + MathX.Sin(t) * 250, 50, 260, 1.4f, 1.2f, .9f, 40);
            if (Data.lines.Count > 0) f.Text(Data.lines[0], 320, 112, 0xffe9b0, .5f); int s = (int)G.PlayTime; f.Text($"TREASURE {G.Gems}    FRUIT {G.Food}    TIME {s / 60}:{s % 60:00}", 320, 140, 0xffffff, .5f); if (Data.lines.Count > 1) f.Text(Data.lines[1], 320, 158, 0xff8a1c, .5f);
            if (Time > 1.2f) f.Text((G.Touch ? "TAP TO " : "PRESS SPACE TO ") + (G.MoreToCome ? "GO ON" : "PLAY AGAIN"), 320, 186, 0xffffff, .5f, 32);
        }
    }

    /// <summary>A plain talking scene for quick story beats: each line in "lines" waits for a button. "level" is not used.</summary>
    [Named("story")]
    public sealed class StoryStage : Stage
    {
        int line; float shown;
        protected override void Enter() { line = 0; shown = 0; if (Data.lines.Count > 0) G.Say(Data.lines[0]); }
        public override void Step(Intent input, float dt) { shown += dt; if (!input.Any || shown < .3f) return; shown = 0; line++; if (line < Data.lines.Count) G.Say(Data.lines[line]); else Done = true; }
        public override void Draw(Frame f) { f.Sky(Sky("sky_dawn")); f.Key = new Vec3(.7f, .45f, .3f); f.Sun(320, 210, 70); if (!Layers(f)) { f.Layer("clouds_far", G.Time * 5, 150); f.Layer("mountains_far", 100, 70); f.Layer("mountains_near", 300, 110); } EffectsBehind(f); if (shown > 1 && G.Time % 1 < .7f) f.Text(G.Touch ? "TAP" : "SPACE", 628, 298, 0xffffff, 1); }
    }

    public static class Lightning
    {
        public static void Draw(Frame f, float x0, float y0, float x1, float y1, int seed, int w = 1)
        {
            var r = new System.Random(seed * 7 + 3); float x = x0, y = y0;
            for (int i = 1; i <= 7; i++)
            {
                float nx = MathX.Lerp(x0, x1, i / 7f) + (i < 7 ? ((float)r.NextDouble() - .5f) * 34 : 0), ny = MathX.Lerp(y0, y1, i / 7f) + (i < 7 ? ((float)r.NextDouble() - .5f) * 22 : 0); int n = System.Math.Max(1, (int)System.Math.Max(MathX.Abs(nx - x), MathX.Abs(ny - y)));
                for (int j = 0; j < n; j++) { float a = MathX.Lerp(x, nx, j / (float)n), b = MathX.Lerp(y, ny, j / (float)n); f.Rect(a - w, b, w * 2 + 1, w, 0x6ab0ff); f.Rect(a, b, w, w, 0xffffff); } x = nx; y = ny;
            }
        }
    }
}
