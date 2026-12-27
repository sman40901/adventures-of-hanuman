using System;

namespace Hanuman.Core
{
    /// <summary>
    /// Indra, king of the gods, on his white elephant Airavata. He throws balls of lightning, strikes along a line that shows first, and charges.
    /// Only a spin begun at the right moment turns his blows; one kept up all the time just breaks the sparks. He is never beaten: when his patience is gone he stops playing, and the next stage has the thunderbolt. What he says is in "lines" of the chapter file.
    /// </summary>
    [Named("airavata")]
    public sealed class Airavata : FlightBoss
    {
        enum Mode { Enter, Throw, Aim, Lower, Charge, Enough }
        const float HandX = -29, HandY = -98, Warn = .85f, Reach = 15;
        public override int Full => 5; public override bool Fleeing => mode == Mode.Enough; public override bool Harmless => mode == Mode.Enter || mode == Mode.Enough; public override bool Lunging => mode == Mode.Charge;
        Mode mode; float age, wait, flash, bolt, ex, ey; int count; bool struck;

        public override void Enter(FlightStage s, GameContext g) { base.Enter(s, g); X = 860; Y = 190; g.Music = "battle"; g.Play("thunder"); g.Flash = .6f; g.Say(s.Line(0)); }
        void Go(Mode m, float time) { mode = m; wait = time; count = 0; struck = false; }
        public override void Step(FlightStage s, GameContext g, float dt)
        {
            age += dt; wait -= dt; flash -= dt; bolt -= dt;
            switch (mode)
            {
                case Mode.Enter: X = MathX.Follow(X, 515, 1.7f, dt); s.Safe = Math.Max(s.Safe, .1f); if (age > 3.6f && count == 0) { count = 1; g.Say(s.Line(1)); } if (age > 7) { Go(Mode.Throw, .8f); g.Say(s.Line(2)); } break;
                case Mode.Throw:
                    X = MathX.Follow(X, 515, 2.5f, dt); Y = MathX.Follow(Y, 185 + MathX.Sin(age * 1.1f) * 45, 3, dt); if (wait > 0) break;
                    count++; wait = Strength < 3 ? .95f : 1.25f; float hx = X + HandX, hy = Y + HandY, a = (float)Math.Atan2(s.Y - hy, s.X - hx); s.Add(new FlightStage.Flyer { Kind = "spark", Returns = true, X = hx, Y = hy, Vx = MathX.Cos(a) * 205, Vy = MathX.Sin(a) * 205, R = 12 }); g.Play("dart");
                    if (count >= 3) { Go(Mode.Aim, Warn); Take(s); g.Say(s.Line(3)); } break;
                case Mode.Aim:
                    if (wait > 0) break; bolt = .28f; g.Flash = .35f; g.Shake = .3f; g.Play("thunder"); if (Near(s.X, s.Y) < Reach) s.Hurt();
                    if (++count >= (Strength < 3 ? 3 : 2)) { Go(Mode.Lower, 1.1f); g.Say(s.Line(4)); g.Play("roar"); } else { wait = Warn + .25f; Take(s); } break;
                case Mode.Lower: X = MathX.Follow(X, 555, 3, dt); Y = MathX.Follow(Y, MathX.Clamp(s.Y + 5, 120, 235), 4, dt); if (wait <= 0) Go(Mode.Charge, 9); break;
                case Mode.Charge:
                    X -= 470 * dt; if (X < -40) { X = 760; Go(Mode.Throw, 1.6f); break; }
                    if (MathX.Abs(X - 20 - s.X) < 56 && MathX.Abs(Y + 10 - s.Y) < 62) { if (s.Striking && !struck) { Go(Mode.Throw, 1.5f); Hit(s, g); s.Safe = .9f; } else s.Hurt(); } break;
                default: s.Safe = 1; X = MathX.Follow(X, 500, 2, dt); Y = MathX.Follow(Y, 200, 2, dt); if (age > 4.2f) s.Finish(); break;
            }
        }
        // The line runs from his raised hand through Hanuman and on to the edge of the screen.
        void Take(FlightStage s) { float dx = s.X - X - HandX, dy = s.Y - Y - HandY, k = 900 / Math.Max(1, MathX.Len(dx, dy)); ex = X + HandX + dx * k; ey = Y + HandY + dy * k; }
        float Near(float x, float y) { float ax = X + HandX, ay = Y + HandY, dx = ex - ax, dy = ey - ay, k = MathX.Clamp(((x - ax) * dx + (y - ay) * dy) / Math.Max(1, dx * dx + dy * dy)); return MathX.Len(x - ax - dx * k, y - ay - dy * k); }
        /// <summary>How soon the bolt falls, or less than nothing if none is aimed. For anyone who wants to dodge it.</summary>
        public float Threat(float x, float y) => mode == Mode.Aim && Near(x, y) < Reach + 14 ? wait : -1;

        public override void Hit(FlightStage s, GameContext g)
        {
            Strength = Math.Max(0, Strength - g.HeroDamage); flash = .16f; g.Shake = .35f; g.Play("thud"); g.Burst(X - 50, Y, 22, new[] { 0xffffff, 0xffd040, 0x9ad0ff }, 210, 0); if (Strength > 0) return;
            Go(Mode.Enough, 0); age = 0; foreach (var t in s.Things) t.Gone = true; g.Play("roar"); g.Say(s.Line(5));
        }
        public override void Draw(Frame f, float t)
        {
            float y = Y + MathX.Sin(t * 2) * 4, hx = X + HandX, hy = y + HandY; f.Sprite("clouds", "storm_1", X + 20, y + 78); f.Sprite("indra", "indra", X, y); if (flash > 0) f.Dye(new Vec3(1.8f, 1.8f, 1.8f)); f.Sprite("clouds", "storm_2", X - 30, y + 90);
            float k = mode == Mode.Aim ? 1 - MathX.Clamp(wait / Warn) : 0; f.Glow(hx, hy, 26 + k * 30, 0x80c0ff, .5f + k * .4f); f.Light(hx, hy, 190 + k * 120, .9f, 1.2f, 2, 50); if ((int)(t * 9) % 4 == 0) Lightning.Draw(f, hx, hy, hx + 26, hy - 34, (int)(t * 11));
            if (mode == Mode.Aim && wait < Warn) { float dx = ex - hx, dy = ey - hy, l = Math.Max(1, MathX.Len(dx, dy)); for (float q = 24; q < l; q += 13) { float px = hx + dx * q / l, py = hy + dy * q / l; if (px < -8 || py > 320 || py < -8) break; f.Rect(px - 1, py - 1, 3, 3, (int)(t * 14) % 2 == 0 ? 0xffffff : 0x70b8ff, .35f + k * .6f); } }
            if (bolt > 0) { Lightning.Draw(f, hx, hy, ex, ey, (int)(t * 30), 3); Lightning.Draw(f, hx, hy, ex, ey, (int)(t * 30) + 9, 1); }
        }
    }
}
