using System;

namespace Hanuman.Core
{
    /// <summary>Mainaka, the golden mountain that rises from the sea to offer Hanuman a rest. He touches it in thanks, and flies on. "lines": as it rises, its offer, his answer.</summary>
    [Named("mainaka")]
    public sealed class Mainaka : FlightBoss
    {
        public override int Full => 1; public override bool Harmless => true; public override bool Fleeing => true; float age, met; float rise;
        public override void Enter(FlightStage s, GameContext g) { base.Enter(s, g); X = 760; Y = 330; g.Shake = .5f; g.Play("gate"); g.Say(s.Line(0)); }
        public override void Step(FlightStage s, GameContext g, float dt)
        {
            age += dt; s.Safe = Math.Max(s.Safe, .1f); X = MathX.Follow(X, met > 1.2f ? -260 : 430, met > 1.2f ? .8f : 1.2f, dt); rise = MathX.Follow(rise, met > 1.2f ? 0 : 1, 1.5f, dt); Y = 330;
            if (age > 2.6f && age - dt <= 2.6f) g.Say(s.Line(1)); if (met > 0) { met += dt; if (met > 5) s.Finish(); return; }
            if (age > 3.6f && MathX.Abs(s.X - X) < 110 && s.Y > 170 || age > 14) { met = dt; g.Strength = g.Hero.strength; g.Play("fruit"); g.Flash = .3f; g.Burst(s.X, s.Y + 20, 40, GameContext.Fire, 170, 0); g.Say(s.Line(2)); }
        }
        public override void Hit(FlightStage s, GameContext g) { }
        public override void Draw(Frame f, float t) { f.Glow(X, 230, 190, 0xffb030, .4f * rise); f.Light(X, 190, 320, .5f, .34f, .12f, 60); f.Sprite("mainaka", "mainaka", X, Y + (1 - rise) * 160); }
    }

    /// <summary>
    /// Surasa, mother of the Nagas. By her rule all who pass must enter her mouth. The longer Hanuman holds a button the larger he grows, and the wider she gapes;
    /// when she can open no further he lets go, is small again, and darts in and out. "lines": her rule, how to grow, now!, too late, her blessing.
    /// </summary>
    [Named("surasa")]
    public sealed class Surasa : FlightBoss
    {
        enum Mode { Enter, Dare, Gape, Snap, Bless } Mode mode; float age, wait, jaw; public override int Full => 1;
        public override bool Harmless => mode == Mode.Enter || mode == Mode.Bless; public override bool Fleeing => mode == Mode.Bless; public override bool Grows => mode == Mode.Dare || mode == Mode.Gape;
        /// <summary>Her mouth stands open as wide as it goes: the moment to be small.</summary>
        public bool Open => mode == Mode.Gape;
        float MouthX => X - 40; float MouthY => Y + 8;
        public override void Enter(FlightStage s, GameContext g) { base.Enter(s, g); X = 820; Y = 180; g.Music = "battle"; g.Play("roar"); g.Shake = .5f; g.Say(s.Line(0)); }
        void Go(Mode m, float time) { mode = m; wait = time; age = 0; }
        public override void Step(FlightStage s, GameContext g, float dt)
        {
            age += dt; wait -= dt; float want = 0; Y = 180 + MathX.Sin(g.Time * 1.2f) * 14; X = MathX.Follow(X, mode == Mode.Snap ? 430 : 500, 2, dt);
            switch (mode)
            {
                case Mode.Enter: s.Safe = Math.Max(s.Safe, .1f); want = .2f; if (age > 5) { Go(Mode.Dare, 0); g.Say(s.Line(1)); } break;
                case Mode.Dare: want = (s.Size - 1) / 2; if (s.Size > 2.9f) { Go(Mode.Gape, 3.4f); g.Play("roar"); g.Say(s.Line(2)); } else if (age > 9) { age = 0; g.Say(s.Line(1)); } break;
                case Mode.Gape:
                    want = 1; if (s.Size < 1.35f && MathX.Len(s.X - MouthX, s.Y - MouthY) < 58) { Strength = 0; Go(Mode.Bless, 0); s.Safe = 6; g.Flash = .7f; g.Play("leap"); g.Heal(2); g.Burst(MouthX, MouthY, 50, new[] { 0xffffff, 0x7fd8e8, 0xffe080 }, 260, 0); g.Say(s.Line(4)); break; }
                    PullX = s.Size < 1.35f ? 170 : 0; PullY = s.Size < 1.35f ? MathX.Clamp((MouthY - s.Y) * 2, -90, 90) : 0; if (wait <= 0) { Go(Mode.Snap, 1.6f); s.Safe = 0; s.Hurt(); g.Shake = .5f; g.Play("thud"); g.Say(s.Line(3)); } break;
                case Mode.Snap: want = 0; if (wait <= 0) Go(Mode.Dare, 0); break;
                default: want = .1f; if (age > 5.5f) { X += 60 * dt; Y += age * 20; } if (age > 7) s.Finish(); break;
            }
            if (mode != Mode.Gape) PullX = PullY = 0; jaw = MathX.Follow(jaw, want, 8, dt);
        }
        public override void Hit(FlightStage s, GameContext g) { }
        public override void Draw(Frame f, float t)
        {
            f.Glow(MouthX, MouthY, 60 + jaw * 70, mode == Mode.Gape ? 0xffe080 : 0x40c0a0, .3f + jaw * .3f); f.Light(X - 70, Y, 260, .5f, .9f, .8f, 60); f.Sprite("surasa", "jaw_" + MathX.Clamp(MathX.Round(jaw * 3), 0, 3), X, Y); if (mode == Mode.Bless) f.Glow(X, Y, 170, 0xffe0a0, .5f);
            if (mode == Mode.Dare || mode == Mode.Gape) { f.Text(mode == Mode.Gape ? "LET GO! FLY IN!" : "HOLD TO GROW", 320, 12, t % .7f < .5f ? 0xffffff : 0xffd040, .5f, 32); }
        }
    }

    /// <summary>
    /// Simhika, who seizes flyers by their shadow. She drags Hanuman towards her and sends dark hands, which a spin throws back.
    /// When she gapes to swallow him, spinning into her mouth tears her from within. "lines": as she grips him, how to fight, she gapes, she is beaten.
    /// </summary>
    [Named("simhika")]
    public sealed class Simhika : FlightBoss
    {
        enum Mode { Enter, Drag, Gape, Shut, Sink } Mode mode; float age, wait, shot, jaw, flash; public override int Full => 6;
        public override bool Harmless => mode == Mode.Enter || mode == Mode.Sink; public override bool Fleeing => mode == Mode.Sink; public override bool Lunging => mode == Mode.Gape;
        float MouthX => X - 40; float MouthY => Y + 6;
        /// <summary>Where a spin will hurt her, while she gapes.</summary>
        public bool Open => mode == Mode.Gape;
        public override void Enter(FlightStage s, GameContext g) { base.Enter(s, g); X = 820; Y = 230; g.Music = "battle"; g.Play("roar"); g.Shake = .6f; g.Say(s.Line(0)); }
        void Go(Mode m, float time) { mode = m; wait = time; age = 0; }
        public override void Step(FlightStage s, GameContext g, float dt)
        {
            age += dt; wait -= dt; flash -= dt; float want = .1f; X = MathX.Follow(X, 505, 1.6f, dt); PullX = PullY = 0;
            switch (mode)
            {
                case Mode.Enter: s.Safe = Math.Max(s.Safe, .1f); PullX = 40; if (age > 4.5f) { Go(Mode.Drag, 5.5f); shot = .6f; g.Say(s.Line(1)); } break;
                case Mode.Drag:
                    Y = MathX.Follow(Y, 200 + MathX.Sin(age * 1.4f) * 50, 2, dt); PullX = 62; shot -= dt; if (shot <= 0) { shot = Strength < 4 ? .95f : 1.25f; float a = (float)Math.Atan2(s.Y - MouthY, s.X - MouthX); s.Add(new FlightStage.Flyer { Kind = "orb", X = MouthX, Y = MouthY, Vx = MathX.Cos(a) * 195, Vy = MathX.Sin(a) * 195, R = 13 }); g.Play("dart"); }
                    if (s.X > X - 105 && s.Safe <= 0) s.Hurt(); if (wait <= 0) { Go(Mode.Gape, 3); g.Play("roar"); g.Say(s.Line(2)); } break;
                case Mode.Gape: want = 1; PullX = 150; PullY = MathX.Clamp((MouthY - s.Y) * 1.5f, -70, 70); if (MathX.Len(s.X - MouthX, s.Y - MouthY) < 62) { if (s.Spinning) { Hit(s, g); if (mode == Mode.Sink) break; Hit(s, g); } else s.Hurt(); s.Safe = Math.Max(s.Safe, 1.1f); if (mode != Mode.Sink) Go(Mode.Shut, 1.3f); } else if (wait <= 0) Go(Mode.Shut, .8f); break;
                case Mode.Shut: want = 0; PullX = -330; if (wait <= 0) { Go(Mode.Drag, 5); shot = .8f; } break;
                default: want = .8f; s.Safe = 1; Y += (20 + age * 40) * dt; if (age > 4.5f) s.Finish(); break;
            }
            jaw = MathX.Follow(jaw, want, 8, dt);
        }
        public override void Hit(FlightStage s, GameContext g)
        {
            if (mode == Mode.Sink) return; Strength = Math.Max(0, Strength - g.HeroDamage); flash = .16f; g.Shake = .4f; g.Play("thud"); g.Burst(MouthX, MouthY, 26, new[] { 0x40e0c0, 0xffffff, 0x8060e0 }, 220, 0); if (Strength > 0) return;
            Go(Mode.Sink, 0); foreach (var o in s.Things) o.Gone = true; g.Flash = .6f; g.Play("roar"); g.Say(s.Line(3));
        }
        public override void Draw(Frame f, float t)
        {
            f.Glow(X - 20, Y, 150, 0x203a80, .5f); f.Light(X - 80, Y, 240, .4f, .7f, .9f, 60); f.Sprite("simhika", "jaw_" + MathX.Clamp(MathX.Round(jaw * 3), 0, 3), X, Y); if (flash > 0) f.Dye(new Vec3(2, 2, 2));
            // Her grip: dark threads along the water to his shadow.
            if (PullX > 0) for (int i = 0; i < 60; i++) { float k = (i / 60f + t * .6f) % 1; f.Rect(MathX.Lerp(X - 60, 130, k), 300 + MathX.Sin(k * 14 + t * 6 + i % 3 * 2) * 6, 6, 2, i % 3 == 0 ? 0x60a0d0 : 0x101830, .8f); }
        }
    }
}
