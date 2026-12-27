using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>A flight: to the sun, or with "sun": false through a storm. "length" is its time in seconds, "difficulty" scales how fast hazards come, "hazards" says which, and "boss" names who waits at the end, or "none".</summary>
    [Named("flight")]
    public sealed class FlightStage : Stage
    {
        /// <summary>What "hazards" can name.</summary>
        public static readonly string[] Hazards = { "fire", "spark", "storm", "orb", "arrow" };
        public sealed class Flyer { public string Kind; public float X, Y, Vx, Vy, R, Seed; public int Look; public bool Back, Used, Gone, Returns; }
        public float X, Y, Heat, Progress, Safe; public bool Spinning => spin > 0;
        /// <summary>The first moment of a spin, the only one that sends lightning back.</summary>
        public bool Striking => spin > SpinTime - .19f;
        public readonly List<Flyer> Things = new List<Flyer>(); public FlightBoss Boss { get; private set; }
        const float SpinTime = .42f; float vx, vy, spin, cool, spawn, windWait, inWind; FrameData prey, load;
        /// <summary>How large he has made himself. Only grows while a boss asks for it.</summary>
        public float Size { get; private set; } = 1; bool Carrying => load != null;
        /// <summary>A line of the chapter file, for bosses that speak.</summary>
        public string Line(int i) => i < Data.lines.Count ? Data.lines[i] : "";

        public override string Whereabouts => $"{(int)(Progress * 12)} {Boss?.Strength}"; public override float HelpX => X; public override float HelpY => Y;
        public override float Meter(out int dark, out int light) { if (Boss != null) { dark = 0x7058b4; light = 0xb8a0ec; return Boss.Strength / (float)Boss.Full; } if (!Data.sun) { dark = 0x2050a0; light = 0x70b8ff; return Progress; } dark = 0xa02010; light = 0xff6a30; return Heat; }
        protected override void Enter() { X = 130; Y = 170; vx = vy = Heat = spin = cool = spawn = 0; Safe = 1; windWait = .6f; Things.Clear(); Boss = null; prey = G.Content.Picture(Data.ahead); load = G.Content.Picture(Data.carry); Size = 1; }
        public override void Retry() { float p = Boss != null ? .97f : Math.Max(0, Progress - .12f); base.Retry(); Progress = p; }
        public override void Remember(StageSave s) { s.used = true; s.progress = Boss != null ? .97f : Progress; }
        public override void Restore(StageSave s) => Progress = MathX.Clamp(s.progress, 0, .97f);
        public void Add(Flyer t) => Things.Add(t);
        public void ClearThings() => Things.Clear();
        public void Finish() => Done = true;
        public void Cool() => Heat = 0;
        public void Hurt() { if (Safe > 0 || !G.Harm(Data.damage)) return; Safe = 1.2f; G.Shake = .3f; G.Play("hurt"); }

        public override void Step(Intent input, float dt)
        {
            G.PlayTime += dt; Safe -= dt; spin -= dt; cool -= dt; inWind = Math.Max(0, inWind - dt); if (Boss == null) Progress = Math.Min(1, Progress + dt / Data.length);
            bool grows = Boss != null && Boss.Grows; Size = MathX.Clamp(grows && (input.ActionHeld || input.JumpHeld) ? Size + dt * 1.1f : MathX.Follow(Size, 1, 7, dt), 1, 3);
            float pace = Carrying ? 145 : 190; vx = MathX.Follow(vx, input.X * pace, 6, dt); vy = MathX.Follow(vy, input.Y * pace, 6, dt); if (Boss != null) { X += Boss.PullX * dt; Y += Boss.PullY * dt; } X = MathX.Clamp(X + vx * dt, 40, 560); Y = MathX.Clamp(Y + vy * dt, Carrying ? 110 : 34, 286);
            if (input.Any && cool <= 0 && !grows) { spin = SpinTime; cool = .56f; G.Play("hit"); }
            if (Data.sun) Heat = MathX.Clamp(Heat + dt * (.04f + Progress * .035f)); if (Heat >= 1) { Heat = .5f; Safe = 0; Hurt(); G.Say("Too hot! Ride the wind to cool down."); }
            Spawn(dt); foreach (var o in Things) StepThing(o, dt); Things.RemoveAll(o => o.Gone);
            if (Progress >= 1 && Boss == null) { Things.RemoveAll(o => o.Kind != "wind"); windWait = 3; if (string.IsNullOrEmpty(Data.boss) || Data.boss == "none") { Done = true; return; } Boss = Registry.Bosses.Make(Data.boss); Boss.Enter(this, G); }
            Boss?.Step(this, G, dt);
        }

        void Spawn(float dt)
        {
            spawn -= dt; windWait -= dt; if (windWait <= 0) { windWait = 5; Add(new Flyer { Kind = "wind", X = 700, Y = G.Random(70, 250), Vx = -125, Seed = G.Random(0, 9) }); }
            if (spawn > 0 || Boss != null) return; spawn = MathX.Lerp(1.2f, .62f, Progress) / Math.Max(.1f, Data.difficulty);
            string kind = Data.hazards.Count == 0 ? null : Data.hazards[G.Rng.Next(Data.hazards.Count)];
            if (kind == "arrow") { float y0 = G.Random(40, 300); Add(new Flyer { Kind = "arrow", X = 700, Y = y0, Vx = -250 - Progress * 60, Vy = (Y - y0) * .22f, R = 7 }); }
            else if (kind == "orb") Add(new Flyer { Kind = "orb", X = 690, Y = G.Random(40, 280), Vx = -180 - Progress * 60, R = 12 });
            else if (kind == null ? G.Random() < .55f + Progress * .2f : kind != "storm") Add(new Flyer { Kind = kind ?? (Data.sun ? "fire" : "spark"), X = 690, Y = G.Random(30, 290), Vx = -165 - Progress * 95, Vy = G.Random(-17, 17), R = 11 }); else Add(new Flyer { Kind = "storm", X = 740, Y = G.Random(40, 280), Vx = -90 - Progress * 30, Look = G.Rng.Next(3), Seed = G.Random(0, 5) });
            if (G.Random() < .4f) Add(new Flyer { Kind = "mango", X = 690, Y = G.Random(50, 270), Vx = -130 });
        }

        void StepThing(Flyer o, float dt)
        {
            o.X += o.Vx * dt; o.Y += o.Vy * dt; float dx = X - o.X, dy = Y - o.Y; if (o.X < (o.Kind == "wind" ? -300 : -120) || o.X > 860) o.Gone = true;
            switch (o.Kind)
            {
                case "wind": if (dx > 0 && dx < 240 && MathX.Abs(dy - MathX.Sin(dx * .016f + o.Seed) * 20) < 32) { Heat = Math.Max(0, Heat - dt * .85f); inWind = .3f; if (!o.Used) { o.Used = true; G.Play("wind"); } } break;
                case "mango": if (MathX.Len(dx, dy) < 27) { o.Gone = true; G.Food++; if (G.Food % 3 == 0) G.Heal(1); G.Play("fruit"); G.Burst(o.X, o.Y, 8, GameContext.Fire, 80, 0); } break;
                case "storm": if (MathX.Abs(dx) < 50 && MathX.Abs(dy) < 24 || Carrying && MathX.Abs(dx) < 66 && MathX.Abs(dy - 62) < 26) Hurt(); break;
                default:
                    if (o.Back) { if (Boss != null && !Boss.Fleeing && MathX.Len(Boss.X - o.X, Boss.Y - o.Y) < 62) { o.Gone = true; Boss.Hit(this, G); } break; }
                    if (MathX.Len(dx, dy) >= o.R + (Spinning ? 30 : 13)) break;
                    if (!Spinning) { o.Gone = true; Hurt(); if (Data.sun) Heat = MathX.Clamp(Heat + .1f); G.Burst(o.X, o.Y, 10, Colours(o), 100, 0); break; }
                    G.Play("thud"); if ((o.Kind == "orb" || o.Returns && Striking) && Boss != null) { o.Back = true; o.Vx = 390; o.Vy = (Boss.Y - o.Y) / Math.Max(.3f, (Boss.X - o.X) / 390); } else { o.Gone = true; G.Burst(o.X, o.Y, 14, Colours(o), 170, 0); } break;
            }
        }

        static readonly int[] Storm = { 0xffffff, 0x9ad0ff, 0x4a88ff }; static int[] Colours(Flyer o) => o.Kind == "spark" ? Storm : GameContext.Fire;

        public override void Draw(Frame f)
        {
            float t = G.Time, p = MathX.Ease(Progress), r = MathX.Lerp(46, 118, p), sx = MathX.Lerp(560, 590, Progress); f.Ambient = new Vec3(.5f, .4f, .56f); f.Key = new Vec3(.85f, .5f, .28f); f.KeyDir = new Vec3(.8f, -.15f, .55f);
            if (!Data.sun) { f.Ambient = new Vec3(.42f, .44f, .62f); f.Key = new Vec3(.42f, .5f, .75f); f.KeyDir = new Vec3(.5f, -.6f, .6f); } if (Data.ambient != null && Data.ambient.Length > 2) f.Ambient = new Vec3(Data.ambient[0], Data.ambient[1], Data.ambient[2]); if (Data.key != null && Data.key.Length > 2) f.Key = new Vec3(Data.key[0], Data.key[1], Data.key[2]);
            f.Sky(Sky("sky_high")); if (Data.sun) { f.Sun(sx, 150, r); f.Light(sx, 150, 420, .9f, .5f, .22f, 90); } if (!Layers(f)) { f.Layer("clouds_far", t * 26, MathX.Lerp(150, 200, p)); f.Layer("clouds_near", t * 62, MathX.Lerp(196, 236, p)); } EffectsBehind(f);
            if (prey != null && Boss == null) f.Sprite(prey.Home(null), prey, 545 + MathX.Sin(t * 1.7f) * 22, MathX.Lerp(150, Y, .25f) + MathX.Sin(t * 2.6f) * 16, true);
            foreach (var o in Things) if (o.Kind == "wind") Streaks(f, o, t);
            foreach (var o in Things) if (o.Kind == "fire" || o.Kind == "orb") f.Glow(o.X, o.Y, 30, o.Kind == "orb" && !o.Back ? 0x8050ff : 0xff6a18, .55f);
            foreach (var o in Things) switch (o.Kind)
            {
                case "wind": break; case "arrow": f.Arrow(o.X, o.Y, o.Vx, o.Vy, 0xff9a50); break;
                case "storm": f.Sprite("clouds", "storm_" + o.Look, o.X, o.Y); if (MathX.Sin(t * 5 + o.Seed) > .7f) { Lightning.Draw(f, o.X - 10, o.Y + 18, o.X + 4, o.Y + 62, (int)(t * 14)); f.Light(o.X, o.Y + 20, 100, .8f, 1.1f, 2); } break;
                case "spark": Spark(f, o.X, o.Y, o.R, t + o.Vx); break;
                case "mango": f.Sprite("items", "mango", o.X, o.Y); break;
                default: bool dark = o.Kind == "orb" && !o.Back; f.Clip("fx", dark ? "orb" : "fire", t, o.X, o.Y, o.Vx > 0); if (dark) f.Light(o.X, o.Y, 110, .9f, .5f, 1.8f); else f.Light(o.X, o.Y, 110, 1.6f, .8f, .3f); break;
            }
            Boss?.Draw(f, t);
            if (inWind > 0) for (int i = 0; i < 14; i++) { float a = t * 7 + i * .45f; f.Rect(X + MathX.Cos(a) * 34, Y + MathX.Sin(a) * 24, 2, 1, 0xc8f8ff); }
            if (Spinning) for (int i = 0; i < 26; i++) { float a = -t * 22 + i * .13f; f.Rect(X + MathX.Cos(a) * 33, Y + MathX.Sin(a) * 33, 3, 2, i < 9 ? 0xfffbd0 : i < 18 ? 0xffb030 : 0xd83810); }
            if (Safe <= 0 || MathX.Mod((int)(Safe * 16), 2) == 0 || Boss != null && Boss.Harmless) { var h = G.Content.Sheet(G.Hero.sheet); if (load != null) f.Sprite(load.Home(null), load, X + 6, Y - 22); f.Sprite(h, Spinning && !Carrying ? h.Step("spin", (int)((1 - spin / SpinTime) * 8)) : h.At("fly", t), X, Y + 32); f.Scale(Size, X, Y); }
            G.DrawSparks(f); if (Heat > .65f) f.Tint = new Vec3(1 + (Heat - .65f) * .9f, 1 - (Heat - .65f) * .4f, 1 - (Heat - .65f) * .9f);
        }
        /// <summary>A ball of lightning.</summary>
        public static void Spark(Frame f, float x, float y, float r, float t)
        {
            f.Glow(x, y, r * 3.2f, 0x4a90ff, .7f); f.Glow(x, y, r * 1.5f, 0xffffff, .9f); f.Light(x, y, 120, .7f, 1.1f, 2);
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + (int)(t * 12) * 1.7f; Lightning.Draw(f, x, y, x + MathX.Cos(a) * r * 1.9f, y + MathX.Sin(a) * r * 1.9f, (int)(t * 14) + i); }
        }
        static void Streaks(Frame f, Flyer o, float t) { for (int j = -3; j <= 3; j++) for (int i = 0; i < 48; i++) { int q = i * 5 + MathX.Mod(j * 7, 5); if (MathX.Mod(i + j * 3 + (int)(t * 14), 11) > 7 - Math.Abs(j)) continue; f.Rect(o.X + q, o.Y + MathX.Sin(q * .016f + o.Seed) * 20 + j * 8, 5, Math.Abs(j) < 2 ? 2 : 1, j % 2 != 0 ? 0x7fd8e8 : 0xe8ffff); } }
    }
}
