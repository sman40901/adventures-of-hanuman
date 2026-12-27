using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>
    /// The struck child falls and the player is the wind that carries him: left and right, up and down. Gusts gathered on the way soften the fall, every fourth gives strength back, clouds and lightning hurt.
    /// "length" is the time in seconds. "lines": said halfway, near the ground, and when he lands.
    /// </summary>
    [Named("fall")]
    public sealed class FallStage : Stage
    {
        public sealed class Thing { public string Kind; public float X, Y, Wait, Seed; public int Look; public bool Gone, Struck; }
        public float X, Y, Progress, Safe, Wind; public readonly List<Thing> Things = new List<Thing>(); public bool Landing => land > 0;
        int caught; float vx, vy, spawn, gust, land, turn; bool half, near; const float Column = 26, Speed = 235;
        public override string Whereabouts => $"{(int)(Progress * 12)}"; public override float HelpX => X; public override float HelpY => Y;
        public override float Meter(out int dark, out int light) { dark = 0x2a7f90; light = 0x9ff0ff; return Wind; }
        protected override void Enter() { X = 320; Y = 110; vx = vy = spawn = land = turn = Progress = Wind = caught = 0; Safe = 1.2f; gust = .8f; half = near = false; Things.Clear(); }
        public override void Retry() { float p = Math.Max(0, Progress - .15f); base.Retry(); Progress = p; }
        public override void Remember(StageSave s) { s.used = !Landing; s.progress = Progress; }
        public override void Restore(StageSave s) => Progress = MathX.Clamp(s.progress, 0, .95f);
        void Line(int i) { if (i < Data.lines.Count) G.Say(Data.lines[i]); }
        void Hurt() { if (Safe > 0 || !G.Harm(Data.damage)) return; Safe = 1.2f; G.Shake = .3f; G.Play("hurt"); }

        public override void Step(Intent input, float dt)
        {
            Safe -= dt; turn += dt * MathX.Lerp(11, 4, Wind);
            if (Landing)
            {
                land += dt; if (land > 1.3f && land - dt <= 1.3f) { G.Shake = MathX.Lerp(1.1f, .4f, Wind); G.Play("thud"); G.Burst(320, 262, 46, GameContext.Dust, 210); Line(2); } Done = land > 5.6f; return;
            }
            G.PlayTime += dt; Progress = Math.Min(1, Progress + dt / Data.length); if (Progress > .45f && !half) { half = true; Line(0); } if (Progress > .85f && !near) { near = true; Line(1); }
            vx = MathX.Follow(vx, input.X * 215, 5, dt); vy = MathX.Follow(vy, input.Y * 120, 5, dt); X = MathX.Clamp(X + vx * dt, 30, 610); Y = MathX.Clamp(Y + vy * dt, 50, 220);
            Spawn(dt); foreach (var o in Things) StepThing(o, dt); Things.RemoveAll(o => o.Gone); if (Progress >= 1) { Things.Clear(); land = dt; }
        }
        void Spawn(float dt)
        {
            spawn -= dt; gust -= dt; if (gust <= 0) { gust = 1.5f; Things.Add(new Thing { Kind = "gust", X = MathX.Clamp(X + G.Random(-170, 170), 50, 590), Y = 380, Seed = G.Random(0, 9) }); }
            if (spawn > 0 || Progress > .94f) return; spawn = MathX.Lerp(1.15f, .7f, Progress) / Math.Max(.1f, Data.difficulty);
            if (G.Random() < .4f) { Things.Add(new Thing { Kind = "bolt", X = MathX.Clamp(X + G.Random(-60, 60), 40, 600), Wait = 1, Seed = G.Random(0, 99) }); return; }
            Things.Add(new Thing { Kind = "storm", X = G.Random(30, 610), Y = 420, Look = G.Rng.Next(3), Seed = G.Random(0, 5) });
        }
        void StepThing(Thing o, float dt)
        {
            float dx = X - o.X, dy = Y - o.Y; if (o.Kind == "bolt") { o.Wait -= dt; if (o.Wait <= 0 && !o.Struck) { o.Struck = true; G.Play("thunder"); G.Flash = .25f; if (MathX.Abs(dx) < Column) Hurt(); } o.Gone = o.Wait < -.25f; return; }
            o.Y -= Speed * dt; if (o.Y < -70) o.Gone = true;
            if (o.Kind == "gust") { if (MathX.Len(dx, dy) < 40) { o.Gone = true; Wind = MathX.Clamp(Wind + .08f); if (++caught % 4 == 0) G.Heal(1); G.Play("wind"); G.Burst(o.X, o.Y, 16, new[] { 0xe8ffff, 0x7fd8e8 }, 130, 0); } }
            else if (MathX.Abs(dx) < 56 && MathX.Abs(dy) < 30) Hurt();
        }

        public override void Draw(Frame f)
        {
            float t = G.Time, p = MathX.Ease(Progress), down = Landing ? MathX.Ease(land / 1.3f) : 0; f.Ambient = new Vec3(.42f, .43f, .6f); f.Key = new Vec3(.5f, .48f, .6f); f.KeyDir = new Vec3(.3f, -.7f, .6f);
            f.Sky(Sky("sky_high")); if (!Layers(f)) { f.Layer("clouds_far", t * 4, MathX.Lerp(330, 172, p)); f.Layer("mountains_far", 120, MathX.Lerp(390, 150, p) - down * 40); f.Layer("mountains_near", 420, MathX.Lerp(520, 260, p) - down * 100); } EffectsBehind(f);
            // Air rushing up past him.
            for (int i = 0; i < 34; i++) { float s = MathX.Mod(i * 7919, 640), v = 420 + MathX.Mod(i * 131, 260), y = 380 - (t * v + i * 97) % 440; if (!Landing) f.Rect(s, y, 1, 14 + MathX.Mod(i * 13, 18), 0xbfe0ff, .22f); }
            foreach (var o in Things) switch (o.Kind)
            {
                case "storm": f.Sprite("clouds", "storm_" + o.Look, o.X, o.Y); if (MathX.Sin(t * 5 + o.Seed) > .6f) { Lightning.Draw(f, o.X - 30, o.Y + 4, o.X + 34, o.Y - 6, (int)(t * 14)); f.Light(o.X, o.Y, 110, .8f, 1.1f, 2); } break;
                case "gust": for (int i = 0; i < 40; i++) { float a = i * .32f + t * 7 + o.Seed, r = 6 + i * .65f; f.Rect(o.X + MathX.Cos(a) * r, o.Y + MathX.Sin(a) * r * .7f, 3, 1, i % 3 == 0 ? 0xffffff : 0x8fe8f8); } f.Glow(o.X, o.Y, 34, 0x60d0e8, .5f); f.Light(o.X, o.Y, 90, .4f, 1, 1.1f); break;
                default: if (o.Wait > 0) { for (int y = 0; y < 316; y += 12) f.Rect(o.X - 1, y + (int)(t * 60) % 12, 3, 4, 0x9ad0ff, .3f + (1 - o.Wait) * .6f); f.Glow(o.X, 0, 40, 0x80c0ff, 1 - o.Wait); } else { Lightning.Draw(f, o.X, -10, o.X, 326, (int)(t * 30), 3); f.Light(o.X, 150, 260, 1.4f, 1.9f, 3, 50); } break;
            }
            var h = G.Content.Sheet(G.Hero.sheet); if (Landing) { Land(f, h, t, down); return; }
            Hold(f, X, Y, t, .35f + Wind * .65f); if (Safe <= 0 || MathX.Mod((int)(Safe * 16), 2) == 0) f.Sprite(h, h.Step("spin", (int)turn), X, Y + 32); G.DrawSparks(f);
        }
        /// <summary>Vayu's arms: wind turning round the child.</summary>
        public static void Hold(Frame f, float x, float y, float t, float power) { int n = (int)(46 * power); for (int i = 0; i < n; i++) { float a = t * 5 + i * MathX.Tau / n * 2, r = 40 + MathX.Sin(i * 1.7f + t * 3) * 7; f.Rect(x + MathX.Cos(a) * r, y + MathX.Sin(a) * r * .72f, 4, 1, i % 3 == 0 ? 0xffffff : 0x8fe8f8, .85f); } f.Glow(x, y, 56, 0x50b8d0, .3f * power); f.Light(x, y, 120, .18f * power, .42f * power, .5f * power, 40); }
        void Land(Frame f, SheetData h, float t, float down)
        {
            f.Sprite("rocks", "summit", 0, MathX.Lerp(420, 268, down));
            bool lies = land > 1.3f; float k = MathX.Ease(land / 1.3f); if (lies) { f.Shadow(320, 268, 84); f.Sprite("hanuman_asleep", "lie", 320, 270); } else f.Sprite(h, h.Step("spin", (int)turn), MathX.Lerp(X, 320, k), MathX.Lerp(Y + 32, 268, k));
            Hold(f, lies ? 320 : MathX.Lerp(X, 320, k), lies ? 248 : MathX.Lerp(Y, 240, k), t, .3f + Wind * .7f); G.DrawSparks(f); f.Fade = MathX.Clamp((land - 4.9f) * 1.6f);
        }
    }
}
