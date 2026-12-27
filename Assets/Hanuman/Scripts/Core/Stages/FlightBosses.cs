using System;

namespace Hanuman.Core
{
    /// <summary>Who waits at the end of a flight. Subclass it, give it a name and write that name as "boss" in the flight's stage.</summary>
    public abstract class FlightBoss
    {
        public float X = 800, Y = 150; public int Strength;
        public abstract int Full { get; }
        /// <summary>Beaten and leaving. Harmless: touching it does nothing. Lunging: it can be struck by spinning.</summary>
        public virtual bool Fleeing => Strength <= 0; public virtual bool Harmless => Fleeing; public virtual bool Lunging => false;
        /// <summary>Grows: holding a button makes Hanuman larger instead of spinning. PullX, PullY: how hard it drags him, in pixels a second.</summary>
        public virtual bool Grows => false; public float PullX, PullY;
        public virtual void Enter(FlightStage s, GameContext g) => Strength = Full;
        /// <summary>Moves and attacks. Call s.Add for shots, s.Hurt to hurt the player and s.Finish when it is over.</summary>
        public abstract void Step(FlightStage s, GameContext g, float dt);
        /// <summary>One of its own shots came back, or it was struck. g.HeroDamage says how hard.</summary>
        public abstract void Hit(FlightStage s, GameContext g);
        public abstract void Draw(Frame f, float t);
    }

    /// <summary>Rahu, the severed head who swallows the sun at eclipses. He spits shadows, lunges, and flees to Indra when beaten.</summary>
    [Named("rahu")]
    public sealed class Rahu : FlightBoss
    {
        enum Mode { Enter, Spit, Aim, Lunge, Flee }
        public override int Full => 5; public override bool Fleeing => mode == Mode.Flee; public override bool Harmless => mode == Mode.Enter || mode == Mode.Flee; public override bool Lunging => mode == Mode.Lunge;
        Mode mode; float age, wait, jaw, flash; int spat; bool struck;

        public override void Enter(FlightStage s, GameContext g) { base.Enter(s, g); g.Music = "battle"; g.Play("roar"); g.Say("RAHU: A child? The sun is MINE to swallow today!"); }
        public override void Step(FlightStage s, GameContext g, float dt)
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
        public override void Hit(FlightStage s, GameContext g)
        {
            Strength = Math.Max(0, Strength - g.HeroDamage); flash = .16f; g.Shake = .35f; g.Play("thud"); g.Burst(X - 30, Y, 22, new[] { 0xb8a0ec, 0xffd040, 0xffffff }, 210, 0); if (Strength > 0) return;
            Go(Mode.Flee, 0); age = 0; foreach (var t in s.Things) t.Gone = true; g.Play("roar"); g.Say("RAHU: Another Rahu has come for the sun! INDRA! Save me!");
        }
        public override void Draw(Frame f, float t) => f.Sprite("rahu", flash > 0 ? "hurt" : "jaw_" + MathX.Clamp(MathX.Round(jaw * 3), 0, 3), X, Y + MathX.Sin(t * 2) * 4);
    }
}
