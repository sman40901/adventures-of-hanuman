using System;

namespace Hanuman.Core
{
    /// <summary>
    /// A scene with people in it, written entirely in the chapter file. Each of "lines" waits for a button.
    /// "actors" says who stands where and from which line to which, "cues" what is heard and seen as a line begins, "ground" names a tileset to stand on ("rocks" is the cave).
    /// </summary>
    [Named("scene")]
    public sealed class SceneStage : Stage
    {
        int line; float shown, leave; readonly float[] since = new float[64];
        public int Line => line;
        protected override void Enter() { line = -1; leave = 0; Array.Clear(since, 0, since.Length); Next(); }
        void Next()
        {
            shown = 0; line++; if (line >= Data.lines.Count) { leave = .001f; return; } if (line < since.Length) since[line] = Time; G.Say(Data.lines[line]);
            foreach (var c in Data.cues) if (c.line == line) { if (!string.IsNullOrEmpty(c.sound)) G.Play(c.sound); if (!string.IsNullOrEmpty(c.music)) G.Music = c.music; G.Flash = Math.Max(G.Flash, c.flash); G.Shake = Math.Max(G.Shake, c.shake); }
        }
        public override void Remember(StageSave s) { s.used = leave <= 0; s.progress = line; }
        public override void Restore(StageSave s) { line = MathX.Clamp((int)s.progress, 0, Math.Max(0, Data.lines.Count - 1)) - 1; Next(); }
        public override void Step(Intent input, float dt) { shown += dt; if (leave > 0) { leave += dt; Done = leave > .6f; return; } if (input.Any && shown > .3f) Next(); }

        public override void Draw(Frame f)
        {
            float t = G.Time; f.Ambient = Rgb(Data.ambient, new Vec3(.6f, .52f, .6f)); f.Key = Rgb(Data.key, new Vec3(.7f, .48f, .3f)); f.KeyDir = new Vec3(.6f, -.4f, .6f); bool cave = Data.ground == "rocks";
            f.Sky(Sky("sky_dawn")); if (!Layers(f) && !cave) { f.Layer("clouds_far", t * 5, 120); f.Layer("mountains_far", 120, 92); }
            if (cave) { f.Sprite("rocks", "back", 0, 0); f.Dye(new Vec3(.4f, .4f, .5f)); } EffectsBehind(f); if (cave) f.Sprite("rocks", "cave", 0, 0); else if (!string.IsNullOrEmpty(Data.ground)) Floor(f);
            foreach (var a in Data.actors) Act(f, a, t); G.DrawSparks(f); f.Fade = MathX.Clamp(leave * 2); if (leave <= 0 && shown > 1 && t % 1 < .7f) f.Text(G.Touch ? "TAP" : "SPACE", 628, 298, 0xffffff, 1);
        }
        void Act(Frame f, ActorData a, float t)
        {
            int now = Math.Min(line, Data.lines.Count - 1); if (now < a.from || a.until >= 0 && now > a.until) return; float age = Time - since[Math.Min(a.from, since.Length - 1)], k = MathX.Ease(age / Math.Max(.01f, a.time));
            float x = a.toX >= 0 ? MathX.Lerp(a.x, a.toX, k) : a.x, y = (a.toY >= 0 ? MathX.Lerp(a.y, a.toY, k) : a.y) + MathX.Sin(t * 1.7f + a.x) * a.sway;
            if (!string.IsNullOrEmpty(a.glow)) { int c = Convert.ToInt32(a.glow, 16); var v = Vec3.Hex(c); f.Glow(x, y - 40 * a.size, 90 * a.size, c, .45f + MathX.Sin(t * 2 + a.x) * .06f); f.Light(x, y - 40 * a.size, 200 * a.size, v.X * 1.1f, v.Y * 1.1f, v.Z * 1.1f, 40); }
            if (string.IsNullOrEmpty(a.sheet)) return; var s = G.Content.Sheet(a.sheet == "hero" ? G.Hero.sheet : a.sheet); if (a.sway == 0 && y > 200) f.Shadow(x, y, 50 * a.size); f.Sprite(s, s.At(a.image, t + a.x * .01f), x, y, a.flip); f.Scale(a.size, x, y); if (a.tint != null && a.tint.Length > 2) f.Dye(Rgb(a.tint, Vec3.One));
        }
        void Floor(Frame f)
        {
            var s = G.Content.Sheet(Data.ground); for (int y = 0; y < 3; y++) for (int x = 0; x < 20; x++) { string at = x % 4 + "" + y; f.Sprite(s, s.Frame("floor_" + at) ?? s.Frame("floor"), x * 32, Data.groundY + y * 32); if (y == 0) { f.Sprite(s, s.Frame("top_moss_" + x % 4), x * 32, Data.groundY); f.Sprite(s, s.Frame("grass_" + x * 5 % 8), x * 32, Data.groundY); } }
        }
        static Vec3 Rgb(float[] c, Vec3 own) => c == null || c.Length < 3 ? own : new Vec3(c[0], c[1], c[2]);
    }
}
