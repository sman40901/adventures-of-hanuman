using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>The flight to the sun. "length" is its time in seconds, "difficulty" scales how fast hazards come, and "level" stays empty.</summary>
    [Named("flight")]
    public sealed class FlightStage : Stage
    {
        public sealed class Flyer { public string Kind; public float X, Y, Vx, Vy, R, Seed; public int Look; public bool Back, Used, Gone; }
        public float X, Y, Heat, Progress, Safe; public bool Spinning => spin > 0; public readonly List<Flyer> Things = new List<Flyer>(); public Rahu Boss { get; private set; }
        float vx, vy, spin, cool, spawn, windWait, inWind;

        public override float Meter(out int dark, out int light) { if (Boss != null) { dark = 0x7058b4; light = 0xb8a0ec; return Boss.Strength / (float)Rahu.Full; } dark = 0xa02010; light = 0xff6a30; return Heat; }
        protected override void Enter() { X = 130; Y = 170; vx = vy = Heat = spin = cool = spawn = 0; Safe = 1; windWait = .6f; Things.Clear(); Boss = null; }
        public override void Retry() { float p = Boss != null ? .97f : Math.Max(0, Progress - .12f); base.Retry(); Progress = p; }
        public void Add(Flyer t) => Things.Add(t);
        public void ClearThings() => Things.Clear();
        public void Finish() => Done = true;
        public void Cool() => Heat = 0;
        public void Hurt() { if (Safe > 0) return; G.Strength--; Safe = 1.2f; G.Shake = .3f; G.Play("hurt"); }

        public override void Step(Intent input, float dt)
        {
            G.PlayTime += dt; Safe -= dt; spin -= dt; cool -= dt; inWind = Math.Max(0, inWind - dt); if (Boss == null) Progress = Math.Min(1, Progress + dt / Data.length);
            vx = MathX.Follow(vx, input.X * 190, 6, dt); vy = MathX.Follow(vy, input.Y * 190, 6, dt); X = MathX.Clamp(X + vx * dt, 40, 560); Y = MathX.Clamp(Y + vy * dt, 34, 286);
            if (input.Any && cool <= 0) { spin = .42f; cool = .56f; G.Play("hit"); }
            Heat = MathX.Clamp(Heat + dt * (.04f + Progress * .035f)); if (Heat >= 1) { Heat = .5f; Safe = 0; Hurt(); G.Say("Too hot! Ride the wind to cool down."); }
            Spawn(dt); foreach (var o in Things) StepThing(o, dt); Things.RemoveAll(o => o.Gone);
            if (Progress >= 1 && Boss == null) { Boss = new Rahu(); Things.RemoveAll(o => o.Kind != "wind"); G.Music = "battle"; G.Play("roar"); windWait = 3; G.Say("RAHU: A child? The sun is MINE to swallow today!"); }
            Boss?.Step(this, G, dt);
        }

        void Spawn(float dt)
        {
            spawn -= dt; windWait -= dt; if (windWait <= 0) { windWait = 5; Add(new Flyer { Kind = "wind", X = 700, Y = G.Random(70, 250), Vx = -125, Seed = G.Random(0, 9) }); }
            if (spawn > 0 || Boss != null) return; spawn = MathX.Lerp(1.2f, .62f, Progress) / Math.Max(.1f, Data.difficulty);
            if (G.Random() < .55f + Progress * .2f) Add(new Flyer { Kind = "fire", X = 690, Y = G.Random(30, 290), Vx = -165 - Progress * 95, Vy = G.Random(-17, 17), R = 11 }); else Add(new Flyer { Kind = "storm", X = 740, Y = G.Random(40, 280), Vx = -90 - Progress * 30, Look = G.Rng.Next(3), Seed = G.Random(0, 5) });
            if (G.Random() < .4f) Add(new Flyer { Kind = "mango", X = 690, Y = G.Random(50, 270), Vx = -130 });
        }

        void StepThing(Flyer o, float dt)
        {
            o.X += o.Vx * dt; o.Y += o.Vy * dt; float dx = X - o.X, dy = Y - o.Y; if (o.X < (o.Kind == "wind" ? -300 : -120) || o.X > 860) o.Gone = true;
            switch (o.Kind)
            {
                case "wind": if (dx > 0 && dx < 240 && MathX.Abs(dy - MathX.Sin(dx * .016f + o.Seed) * 20) < 32) { Heat = Math.Max(0, Heat - dt * .85f); inWind = .3f; if (!o.Used) { o.Used = true; G.Play("wind"); } } break;
                case "mango": if (MathX.Len(dx, dy) < 27) { o.Gone = true; G.Food++; if (G.Food % 3 == 0) G.Heal(1); G.Play("fruit"); G.Burst(o.X, o.Y, 8, GameContext.Fire, 80, 0); } break;
                case "storm": if (MathX.Abs(dx) < 50 && MathX.Abs(dy) < 24) Hurt(); break;
                default:
                    if (o.Back) { if (Boss != null && !Boss.Fleeing && MathX.Len(Boss.X - o.X, Boss.Y - o.Y) < 62) { o.Gone = true; Boss.Hit(this, G); } break; }
                    if (MathX.Len(dx, dy) >= o.R + (Spinning ? 30 : 13)) break;
                    if (!Spinning) { o.Gone = true; Hurt(); Heat = MathX.Clamp(Heat + .1f); G.Burst(o.X, o.Y, 10, GameContext.Fire, 100, 0); break; }
                    G.Play("thud"); if (o.Kind == "orb" && Boss != null) { o.Back = true; o.Vx = 390; o.Vy = (Boss.Y - o.Y) / Math.Max(.3f, (Boss.X - o.X) / 390); } else { o.Gone = true; G.Burst(o.X, o.Y, 14, GameContext.Fire, 170, 0); } break;
            }
        }

        public override void Draw(Frame f)
        {
            float t = G.Time, p = MathX.Ease(Progress), r = MathX.Lerp(46, 118, p), sx = MathX.Lerp(560, 590, Progress); f.Ambient = new Vec3(.5f, .4f, .56f); f.Key = new Vec3(.85f, .5f, .28f); f.KeyDir = new Vec3(.8f, -.15f, .55f);
            f.Sky("sky_high"); f.Sun(sx, 150, r); f.Light(sx, 150, 420, .9f, .5f, .22f, 90); f.Layer("clouds_far", t * 26, MathX.Lerp(150, 200, p)); f.Layer("clouds_near", t * 62, MathX.Lerp(196, 236, p));
            foreach (var o in Things) if (o.Kind == "wind") Streaks(f, o, t);
            foreach (var o in Things) switch (o.Kind)
            {
                case "wind": break;
                case "storm": f.Sprite("clouds", "storm_" + o.Look, o.X, o.Y); if (MathX.Sin(t * 5 + o.Seed) > .7f) { Lightning.Draw(f, o.X - 10, o.Y + 18, o.X + 4, o.Y + 62, (int)(t * 14)); f.Light(o.X, o.Y + 20, 100, .8f, 1.1f, 2); } break;
                case "mango": f.Sprite("items", "mango", o.X, o.Y); break;
                default: bool dark = o.Kind == "orb" && !o.Back; f.Clip("fx", dark ? "orb" : "fire", t, o.X, o.Y, o.Vx > 0); if (dark) f.Light(o.X, o.Y, 110, .9f, .5f, 1.8f); else f.Light(o.X, o.Y, 110, 1.6f, .8f, .3f); break;
            }
            Boss?.Draw(f, t);
            if (inWind > 0) for (int i = 0; i < 14; i++) { float a = t * 7 + i * .45f; f.Rect(X + MathX.Cos(a) * 34, Y + MathX.Sin(a) * 24, 2, 1, 0xc8f8ff); }
            if (Spinning) for (int i = 0; i < 26; i++) { float a = -t * 22 + i * .13f; f.Rect(X + MathX.Cos(a) * 33, Y + MathX.Sin(a) * 33, 3, 2, i < 9 ? 0xfffbd0 : i < 18 ? 0xffb030 : 0xd83810); }
            if (Safe <= 0 || MathX.Mod((int)(Safe * 16), 2) == 0 || Boss != null && Boss.Harmless) { var h = G.Content.Sheet("hero"); f.Sprite(h, Spinning ? h.Step("spin", (int)((1 - spin / .42f) * 8)) : h.At("fly", t), X, Y + 32); }
            G.DrawSparks(f); if (Heat > .65f) f.Tint = new Vec3(1 + (Heat - .65f) * .9f, 1 - (Heat - .65f) * .4f, 1 - (Heat - .65f) * .9f);
        }
        static void Streaks(Frame f, Flyer o, float t) { for (int j = -3; j <= 3; j++) for (int i = 0; i < 48; i++) { int q = i * 5 + MathX.Mod(j * 7, 5); if (MathX.Mod(i + j * 3 + (int)(t * 14), 11) > 7 - Math.Abs(j)) continue; f.Rect(o.X + q, o.Y + MathX.Sin(q * .016f + o.Seed) * 20 + j * 8, 5, Math.Abs(j) < 2 ? 2 : 1, j % 2 != 0 ? 0x7fd8e8 : 0xe8ffff); } }
    }

    /// <summary>Rahu, the severed head who swallows the sun at eclipses. He spits shadows, lunges, and flees to Indra when beaten.</summary>
    public sealed class Rahu
    {
        public const int Full = 5; enum Mode { Enter, Spit, Aim, Lunge, Flee }
        public float X = 800, Y = 150; public int Strength = Full; public bool Fleeing => mode == Mode.Flee; public bool Harmless => mode == Mode.Enter || mode == Mode.Flee; public bool Lunging => mode == Mode.Lunge;
        Mode mode; float age, wait, jaw, flash; int spat; bool struck;

        public void Step(FlightStage s, GameContext g, float dt)
        {
            age += dt; wait -= dt; flash -= dt; float open = 1;
            switch (mode)
            {
                case Mode.Enter: X = MathX.Follow(X, 500, 1.8f, dt); open = age > 1.2f ? .8f + MathX.Sin(age * 9) * .2f : 0; s.Safe = Math.Max(s.Safe, .1f); if (age > 4.4f) { Go(Mode.Spit, 1); g.Say("Spin to bat his shadows back at him."); } break;
                case Mode.Spit:
                    X = MathX.Follow(X, 500, 2.5f, dt); Y = MathX.Follow(Y, 155 + MathX.Sin(age * 1.3f) * 70, 3, dt); open = wait < .35f ? 1 : .05f; if (wait > 0) break;
                    spat++; wait = Strength < 3 ? .95f : 1.25f; float a = (float)Math.Atan2(s.Y - Y - 30, s.X - X + 36); s.Add(new FlightStage.Flyer { Kind = "orb", X = X - 36, Y = Y + 30, Vx = MathX.Cos(a) * 200, Vy = MathX.Sin(a) * 200, R = 13 }); g.Play("dart"); if (spat >= 4) { Go(Mode.Aim, 1); g.Say("He is going to bite! Dodge, or spin at the last moment."); } break;
                case Mode.Aim: X = MathX.Follow(X, 540, 3, dt); Y = MathX.Follow(Y, s.Y - 10, 4, dt); if (wait <= 0) { Go(Mode.Lunge, 9); g.Play("roar"); } break;
                case Mode.Lunge: X -= 520 * dt; if (X < 20) Go(Mode.Spit, 1.5f); if (MathX.Abs(X - s.X) < 58 && MathX.Abs(Y + 10 - s.Y) < 56) { if (s.Spinning && !struck) { struck = true; Go(Mode.Spit, 1.4f); Hit(s, g); s.Safe = .8f; } else s.Hurt(); } break;
                case Mode.Flee: open = .9f; s.Safe = 1; s.Cool(); if (age > 3) { X += 340 * dt; Y -= 80 * dt; } if (age > 5.2f) s.Finish(); break;
            }
            jaw = MathX.Follow(jaw, open, 9, dt);
        }
        void Go(Mode m, float time) { mode = m; wait = time; spat = 0; struck = false; }
        public void Hit(FlightStage s, GameContext g)
        {
            Strength--; flash = .16f; g.Shake = .35f; g.Play("thud"); g.Burst(X - 30, Y, 22, new[] { 0xb8a0ec, 0xffd040, 0xffffff }, 210, 0); if (Strength > 0) return;
            Go(Mode.Flee, 0); age = 0; foreach (var t in s.Things) t.Gone = true; g.Play("roar"); g.Say("RAHU: Another Rahu has come for the sun! INDRA! Save me!");
        }
        public void Draw(Frame f, float t) => f.Sprite("rahu", flash > 0 ? "hurt" : "jaw_" + MathX.Clamp(MathX.Round(jaw * 3), 0, 3), X, Y + MathX.Sin(t * 2) * 4);
    }
}
