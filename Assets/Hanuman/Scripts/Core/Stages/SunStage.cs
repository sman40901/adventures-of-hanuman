using System;

namespace Hanuman.Core
{
    /// <summary>The child opens his mouth to swallow the sun, and Indra arrives.</summary>
    [Named("sun")]
    public sealed class SunStage : Stage
    {
        float open, bite; bool struck;
        protected override void Enter() { open = bite = 0; struck = false; }
        public override void Step(Intent input, float dt)
        {
            if (Time > 2.2f && open < 1) { open = MathX.Clamp(open + (input.Any ? .06f : dt * (input.JumpHeld || input.ActionHeld ? .3f : -.08f))); G.Say(G.Touch ? "Hold a button to open wide!" : "Hold SPACE to open wide!"); }
            if (open < 1) return; bite += dt; if (bite > 1.5f && !struck) { struck = true; G.Flash = 1; G.Shake = .9f; G.Play("thunder"); }
            if (bite > 2.6f && Data.lines.Count > 0) G.Say(Data.lines[0]); Done = bite > 7;
        }
        public override void Draw(Frame f)
        {
            float t = G.Time, o = MathX.Ease(open), d = MathX.Clamp(bite / 1.6f), sx = MathX.Lerp(486, 452, o) - MathX.Ease(bite / 1.5f) * 30, bob = MathX.Round(MathX.Sin(t * 1.4f) * 3), x = MathX.Lerp(168, 190, o);
            f.Ambient = Vec3.Lerp(new Vec3(.42f, .32f, .46f), new Vec3(.2f, .18f, .42f), d); f.Key = Vec3.Lerp(new Vec3(1.05f, .58f, .28f), new Vec3(.4f, .24f, .22f), d); f.KeyDir = new Vec3(.85f, .05f, .5f);
            f.Sky(Sky("sky_high")); f.Sun(sx, 168, MathX.Lerp(98, 86, o)); if (!Layers(f)) f.Layer("clouds_far", t * 12, 205); EffectsBehind(f); f.Sprite("hanuman_closeup", "hand", x + 172, 108 + bob); f.Sprite("hanuman_closeup", "face_" + MathX.Round(open * 4), x, 128 + bob); f.Sprite("hanuman_closeup", "hand", x + 156, 250 - bob);
            if (struck)
            {
                float y = MathX.Lerp(-140, 118, MathX.Ease((bite - 1.5f) / .8f)); f.Sprite("clouds", "storm_0", 500, y + 74); f.Sprite("clouds", "storm_1", 590, y + 78); f.Sprite("indra", "indra", 530, y); f.Sprite("clouds", "storm_2", 540, y + 88); f.Light(500, y - 104, 260, 1.1f, 1.5f, 2.4f, 60);
                if ((int)(t * 9) % 3 != 0) { Lightning.Draw(f, 501, y - 104, 300, 14, (int)(t * 15), 2); Lightning.Draw(f, 501, y - 104, 420, -4, (int)(t * 15) + 5); }
            }
            f.Tint = new Vec3(1 - d * .3f, 1 - d * .32f, 1 - d * .12f); if (Time <= 2.2f || open >= 1) return;
            f.Rect(218, 20, 204, 12, 0x0c050e); f.Rect(219, 21, 202, 10, 0x848e9e); f.Rect(220, 22, 200, 8, 0x1a0a18); f.Rect(220, 22, 200 * open, 8, 0xff8a1c); f.Rect(220, 22, 200 * open, 3, 0xffd040);
        }
    }
}
