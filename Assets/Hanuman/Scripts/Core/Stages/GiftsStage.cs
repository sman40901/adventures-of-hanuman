using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>
    /// The gods give the child their gifts, in the order of "gifts" in the chapter file. Each god's own power rains down. The gift sails through it as a ball of light;
    /// once the child has caught it, that power cannot hurt him any more and turns to treasure where he touches it.
    /// </summary>
    [Named("gifts")]
    public sealed class GiftsStage : Stage
    {
        /// <summary>The powers that "hazard" can name.</summary>
        public static readonly string[] Hazards = { "spark", "fire", "water", "wave", "shadow", "arrow", "iron", "star" };
        public sealed class Drop { public float X, Y, Vx, Vy, Seed; public bool Gone; }
        public float X, Y, Safe, GiftX, GiftY; public int Given { get; private set; } public bool Has { get; private set; } public readonly List<Drop> Drops = new List<Drop>();
        float vx, vy, spawn, wait, age, leave; GiftData Now => Data.gifts[Math.Min(Given, Data.gifts.Count - 1)];
        public override string Whereabouts => leave > 0 ? null : $"{Given} {Has}"; public override float HelpX => X; public override float HelpY => Y;
        public override float Meter(out int dark, out int light) { dark = 0x8a5a10; light = 0xffe080; return Given / (float)Math.Max(1, Data.gifts.Count); }
        protected override void Enter() { X = 320; Y = 220; vx = vy = leave = 0; Safe = 1; Given = 0; Begin(); }
        void Begin() { Has = false; age = 0; spawn = 1.2f; wait = 0; GiftX = 320; GiftY = -60; Drops.Clear(); if (Data.gifts.Count > 0) G.Say(Now.text); }
        public override void Retry() { int n = Given; base.Retry(); Given = n; Begin(); }
        public override void Remember(StageSave s) { s.used = leave <= 0; s.progress = Given; }
        public override void Restore(StageSave s) { Given = MathX.Clamp((int)s.progress, 0, Math.Max(0, Data.gifts.Count - 1)); Begin(); }

        public override void Step(Intent input, float dt)
        {
            Safe -= dt; if (leave > 0 || Data.gifts.Count == 0) { leave += dt; Done = leave > 1.2f; return; }
            G.PlayTime += dt; age += dt; vx = MathX.Follow(vx, input.X * 200, 6, dt); vy = MathX.Follow(vy, input.Y * 200, 6, dt); X = MathX.Clamp(X + vx * dt, 34, 606); Y = MathX.Clamp(Y + vy * dt, 60, 284);
            spawn -= dt; if (spawn <= 0) { spawn = .42f / Math.Max(.1f, Data.difficulty) * (1 - .03f * Given); Fall(); } foreach (var o in Drops) Move(o, dt); Drops.RemoveAll(o => o.Gone);
            if (Has) { wait -= dt; if (wait > 0) return; Given++; if (Given >= Data.gifts.Count) { leave = dt; Drops.Clear(); } else Begin(); return; }
            // The gift waits above for a while, then wanders lower and lower.
            GiftX = 320 + MathX.Sin(age * .8f + Given) * 210; GiftY = MathX.Follow(GiftY, 110 + MathX.Clamp((age - Now.time * .4f) / Now.time) * 100 + MathX.Sin(age * 1.9f) * 26, 1.6f, dt);
            if (age < 1.5f || MathX.Len(GiftX - X, GiftY - Y) > 36) return; Has = true; wait = 3.2f; G.Heal(2); G.Flash = .5f; G.Play("fruit"); G.Play("wind"); G.Say(Now.after); var c = Rgb; G.Burst(X, Y, 40, new[] { c, 0xffffff, c }, 230, 0);
        }
        int Rgb => Convert.ToInt32(Now.colour, 16);
        void Fall()
        {
            bool side = Now.hazard == "wave" || Now.hazard == "arrow"; float x = side ? 680 : MathX.Clamp((G.Random() < .5f ? X : 320) + G.Random(-260, 260), 20, 620);
            Drops.Add(side ? new Drop { X = x, Y = G.Random(60, 290), Vx = -215, Vy = 0, Seed = G.Random(0, 9) } : new Drop { X = x, Y = -20, Vx = G.Random(-24, 24), Vy = 170 + G.Random(0, 50), Seed = G.Random(0, 9) });
        }
        void Move(Drop o, float dt)
        {
            o.X += o.Vx * dt; o.Y += o.Vy * dt; if (o.Y > 340 || o.X < -30) o.Gone = true; if (MathX.Len(o.X - X, o.Y - Y) > 25) return;
            if (Has) { o.Gone = true; G.Gems++; G.Play("chip"); G.Burst(o.X, o.Y, 12, new[] { Rgb, 0xffffff }, 150, 0); } else if (Safe <= 0 && G.Harm(Data.damage)) { o.Gone = true; Safe = 1.2f; G.Shake = .3f; G.Play("hurt"); }
        }

        public override void Draw(Frame f)
        {
            float t = G.Time; int rgb = Rgb; var c = Vec3.Hex(rgb); f.Ambient = Vec3.Lerp(new Vec3(.5f, .44f, .58f), c, .22f); f.Key = new Vec3(.8f, .56f, .34f); f.KeyDir = new Vec3(.3f, -.7f, .6f);
            f.Sky(Sky("sky_dawn")); if (!Layers(f)) { f.Layer("clouds_far", t * 9, 176); f.Layer("mountains_far", 80, 216); f.Layer("clouds_near", t * 20, 250); } EffectsBehind(f);
            f.Glow(320, -20, 330, rgb, .5f); f.Light(320, 10, 480, c.X * .8f, c.Y * .8f, c.Z * .8f, 90); for (int i = 0; i < 7; i++) f.Stretch("shaft", 60 + i * 78 + MathX.Sin(t * .4f + i) * 16, -30, 120, 330, rgb, .22f);
            foreach (var o in Drops) Power(f, Now.hazard, o, t, Has);
            if (!Has) { f.Glow(GiftX, GiftY, 60, rgb, .8f); f.Glow(GiftX, GiftY, 22, 0xffffff, 1); f.Light(GiftX, GiftY, 190, c.X * 1.5f, c.Y * 1.5f, c.Z * 1.5f, 40); for (int i = 0; i < 10; i++) { float a = t * 2 + i * MathX.Tau / 10; f.Rect(GiftX + MathX.Cos(a) * 26, GiftY + MathX.Sin(a) * 26, 3, 3, i % 2 == 0 ? 0xffffff : rgb); } }
            for (int i = 0; i < Math.Min(Data.gifts.Count, Given + (Has ? 1 : 0)); i++) { float a = t * 1.4f + i * MathX.Tau / Math.Max(1, Data.gifts.Count); int g = Convert.ToInt32(Data.gifts[i].colour, 16); f.Glow(X + MathX.Cos(a) * 46, Y + MathX.Sin(a) * 34, 10, g, .9f); f.Rect(X + MathX.Cos(a) * 46 - 1, Y + MathX.Sin(a) * 34 - 1, 3, 3, 0xffffff); }
            if (Has) { f.Glow(X, Y, 70, rgb, .6f); f.Light(X, Y, 200, c.X, c.Y, c.Z, 40); } if (Safe <= 0 || MathX.Mod((int)(Safe * 16), 2) == 0) f.Clip(G.Hero.sheet, "fly", t, X, Y + 32); G.DrawSparks(f); f.Fade = MathX.Clamp(leave);
        }
        /// <summary>One piece of a god's power: spark, fire, water, wave, shadow, arrow, iron or star.</summary>
        static void Power(Frame f, string kind, Drop o, float t, bool tame)
        {
            float a = o.Seed + t * 6; switch (kind)
            {
                case "fire": f.Glow(o.X, o.Y, 30, 0xff6a18, .6f); f.Clip("fx", "fire", t + o.Seed, o.X, o.Y); f.Light(o.X, o.Y, 90, 1.4f, .7f, .25f); break;
                case "wave": case "water": f.Glow(o.X, o.Y, 26, 0x3090ff, .7f); for (int i = 0; i < 14; i++) { float b = i * .45f; f.Rect(o.X + MathX.Cos(b) * 11 + (o.Vx != 0 ? i : 0), o.Y + MathX.Sin(b) * 11 - (o.Vx == 0 ? i : 0), 3, 3, i % 3 == 0 ? 0xffffff : 0x68c0ff, .9f); } break;
                case "shadow": f.Glow(o.X, o.Y, 30, 0x8050ff, .6f); f.Clip("fx", "orb", t + o.Seed, o.X, o.Y); break;
                case "arrow": f.Arrow(o.X, o.Y, o.Vx, o.Vy); break;
                case "iron": f.Glow(o.X, o.Y, 18, 0xffb040, .5f); for (int i = 0; i < 4; i++) { float b = a + i * MathX.Tau / 4; for (int j = 3; j < 14; j += 2) f.Rect(o.X + MathX.Cos(b) * j - 1, o.Y + MathX.Sin(b) * j - 1, 3, 3, j > 9 ? 0xffe0a0 : 0xb0b8c8); } break;
                case "star": f.Glow(o.X, o.Y, 26, 0xffffff, .7f); for (int i = 0; i < 8; i++) { float b = a * .5f + i * MathX.Tau / 8; for (int j = 2; j < (i % 2 == 0 ? 14 : 8); j += 2) f.Rect(o.X + MathX.Cos(b) * j - 1, o.Y + MathX.Sin(b) * j - 1, 2, 2, 0xfff4c0); } break;
                default: FlightStage.Spark(f, o.X, o.Y, 11, t + o.Seed); break;
            }
            if (tame) f.Glow(o.X, o.Y, 20, 0xffe080, .6f);
        }
    }
}
