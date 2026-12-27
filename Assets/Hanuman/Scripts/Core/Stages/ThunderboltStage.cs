using System;

namespace Hanuman.Core
{
    /// <summary>Hanuman takes Airavata for a fruit, and Indra lets the thunderbolt go. The last of "lines" is said when it strikes, the others wait for a button.</summary>
    [Named("thunderbolt")]
    public sealed class ThunderboltStage : Stage
    {
        int line; float shown, hit; bool Struck => hit > 0;
        int Talk => Math.Max(0, Data.lines.Count - 1);
        protected override void Enter() { line = 0; shown = hit = 0; if (Data.lines.Count > 0) G.Say(Data.lines[0]); }
        public override void Step(Intent input, float dt)
        {
            shown += dt; if (Struck) { hit += dt; Done = hit > 6.2f; return; }
            if (line < Talk && !(input.Any && shown > .3f)) return; if (line < Talk) { line++; shown = 0; if (line < Talk) { G.Say(Data.lines[line]); return; } }
            if (shown < 1.1f) return; hit = dt; G.Flash = 1; G.Shake = 1.2f; G.Play("thunder"); G.Play("hurt"); G.Burst(214, 150, 50, new[] { 0xffffff, 0x9ad0ff, 0xffd040 }, 320, 200); if (Data.lines.Count > 0) G.Say(Data.lines[Data.lines.Count - 1]);
        }
        public override void Draw(Frame f)
        {
            float t = G.Time, d = MathX.Clamp(hit / 1.5f), raise = line >= Talk && !Struck ? MathX.Clamp(shown / 1.1f) : 0, ix = 480, iy = 190 + MathX.Sin(t * 1.4f) * 4, hx = ix - 29, hy = iy - 98;
            f.Ambient = Vec3.Lerp(new Vec3(.42f, .42f, .6f), new Vec3(.2f, .2f, .38f), d); f.Key = new Vec3(.45f, .5f, .75f); f.KeyDir = new Vec3(.5f, -.6f, .6f);
            f.Sky(Sky("sky_high")); if (!Layers(f)) f.Layer("clouds_far", t * 10, 190); EffectsBehind(f);
            f.Sprite("clouds", "storm_0", ix + 40, iy + 76); f.Sprite("indra", "indra", ix, iy); f.Sprite("clouds", "storm_1", ix - 24, iy + 90); f.Glow(hx, hy, 30 + raise * 70, 0x80c0ff, .6f + raise * .4f); f.Light(hx, hy, 220 + raise * 260, .9f + raise, 1.3f + raise, 2.2f + raise * 1.5f, 60);
            if (raise > 0 || (int)(t * 9) % 4 == 0) for (int i = 0; i < 1 + raise * 5; i++) { float a = i * 1.3f + (int)(t * 12); Lightning.Draw(f, hx, hy, hx + MathX.Cos(a) * (30 + raise * 50), hy + MathX.Sin(a) * (30 + raise * 50), (int)(t * 13) + i); }
            var h = G.Content.Sheet(G.Content.Hero.sheet); float x = 200, y = 180 + MathX.Sin(t * 2) * 5;
            if (!Struck) f.Sprite(h, h.At("fly", t), x, y); else if (hit < .5f) f.Sprite(h, h.At("hurt", 0), x - hit * 40, y + 20); else { float k = hit - .5f; f.Sprite(h, h.Step("spin", -(int)(k * 9)), x - 20 - k * 26, y + 20 + k * 30 + k * k * 120); }
            if (Struck && hit < .55f) { Lightning.Draw(f, hx, hy, x + 14, y - 34, (int)(t * 30), 4); Lightning.Draw(f, hx, hy, x + 14, y - 34, (int)(t * 30) + 7, 2); f.Glow(x + 14, y - 34, 90, 0xbfe0ff, 1); f.Light(x, y - 30, 300, 2, 2.6f, 4, 60); }
            G.DrawSparks(f); f.Tint = Vec3.Lerp(Vec3.One, new Vec3(.72f, .74f, .95f), d); f.Fade = MathX.Clamp((hit - 5.4f) * 1.6f); if (!Struck && line < Talk && shown > 1 && t % 1 < .7f) f.Text(G.Touch ? "TAP" : "SPACE", 628, 298, 0xffffff, 1);
        }
    }
}
