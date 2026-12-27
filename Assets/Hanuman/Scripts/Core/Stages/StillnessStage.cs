using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>
    /// The player is Vayu, the wind, carrying his hurt child. He takes back his breath from every living thing he passes, and the world grows still.
    /// With "wake": true he gives it back, and the world moves again. "goal" says how many breaths, "lines" is said a quarter, half and all the way through. Storm clouds still hurt the child.
    /// </summary>
    [Named("stillness")]
    public sealed class StillnessStage : Stage
    {
        public sealed class Life { public string Sheet, Clip; public float X, Y, Breath, Seed; public bool Flies, Storm, Still, Gone; public int Look; }
        static readonly string[,] Kinds = { { "boar", "walk" }, { "leopard", "walk" }, { "cobra", "walk" }, { "vulture", "fly" } };
        public float X, Y, Safe, Travel; public int Taken; public readonly List<Life> Lives = new List<Life>(); public bool Leaving => leave > 0;
        float vx, vy, spawn, storm, leave; int said; const float Ground = 292, Speed = 95, Reach = 62;
        float Calm => MathX.Clamp(Taken / (float)Math.Max(1, Data.goal));
        public override float ViewX => Travel;
        public override string Whereabouts => Leaving ? null : $"{Taken}"; public override float HelpX => X; public override float HelpY => Y;
        public override float Meter(out int dark, out int light) { dark = 0x2a7f90; light = 0x9ff0ff; return Calm; }
        protected override void Enter() { X = 150; Y = 150; vx = vy = spawn = leave = Travel = 0; storm = 6; Safe = 1; Taken = said = 0; Lives.Clear(); }
        public override void Retry() { int n = Math.Max(0, Taken - 3); base.Retry(); Taken = n; said = Said; }
        public override void Remember(StageSave s) { s.used = !Leaving; s.progress = Calm; }
        public override void Restore(StageSave s) { Taken = MathX.Clamp(MathX.Round(s.progress * Data.goal), 0, Math.Max(0, Data.goal - 1)); said = Said; }
        int Said => Data.goal > 0 ? Math.Min(2, Taken * 4 / Data.goal) : 0;
        void Line(int i) { if (i < Data.lines.Count) G.Say(Data.lines[i]); }

        public override void Step(Intent input, float dt)
        {
            Safe -= dt; if (Leaving) { leave += dt; X += (120 + leave * 120) * dt; Y = MathX.Follow(Y, 170, 2, dt); Done = leave > 5; return; }
            G.PlayTime += dt; Travel += Speed * dt; vx = MathX.Follow(vx, input.X * 185, 5, dt); vy = MathX.Follow(vy, input.Y * 185, 5, dt); X = MathX.Clamp(X + vx * dt, 40, 560); Y = MathX.Clamp(Y + vy * dt, 40, 262);
            spawn -= dt; storm -= dt; if (spawn <= 0) { spawn = 1.05f; Born(); } if (storm <= 0) { storm = 2.6f / Math.Max(.1f, Data.difficulty); Lives.Add(new Life { Storm = true, X = 730, Y = G.Random(55, 200), Look = G.Rng.Next(3), Seed = G.Random(0, 5) }); }
            foreach (var o in Lives) StepLife(o, dt); Lives.RemoveAll(o => o.Gone); if (Taken >= Data.goal) { leave = dt; Lives.RemoveAll(o => o.Storm); G.Music = ""; }
        }
        void Born()
        {
            int k = G.Rng.Next(Kinds.GetLength(0)); if (!G.Content.Sheets.ContainsKey(Kinds[k, 0])) return; bool flies = Kinds[k, 0] == "vulture";
            Lives.Add(new Life { Sheet = Kinds[k, 0], Clip = Kinds[k, 1], X = 720, Y = flies ? G.Random(60, 170) : Ground, Flies = flies, Breath = 1, Seed = G.Random(0, 9) });
        }
        void StepLife(Life o, float dt)
        {
            o.X -= (Speed + (o.Storm ? 65 : o.Still != Data.wake ? 0 : 24)) * dt; if (o.X < -90) o.Gone = true; float dx = X - o.X, dy = Y - o.Y + (o.Storm || o.Flies ? 0 : 18);
            if (o.Storm) { if (MathX.Abs(dx) < 58 && MathX.Abs(dy) < 30 && Safe <= 0 && G.Harm(Data.damage)) { Safe = 1.2f; G.Shake = .3f; G.Play("hurt"); } return; }
            if (o.Still || MathX.Len(dx, dy) > Reach) return; o.Breath -= dt * 3.2f; if (G.Random() < dt * 40) G.Burst(o.X + G.Random(-14, 14), o.Y - 16, 1, new[] { 0xe8ffff }, 40, -160);
            if (o.Breath > 0) return; o.Still = true; Taken++; if (Taken % 5 == 0) G.Heal(1); G.Play("air"); G.Burst(o.X, o.Y - 16, 14, new[] { 0xe8ffff, 0x7fd8e8 }, 110, -60);
            while (said < Data.lines.Count && Taken * 4 >= Data.goal * (said == 2 ? 4 : said + 1)) Line(said++);
        }

        public override void Draw(Frame f)
        {
            float t = G.Time, c = Leaving ? 1 : Calm; if (Data.wake) c = 1 - c; f.Ambient = Vec3.Lerp(new Vec3(.8f, .74f, .76f), new Vec3(.42f, .46f, .6f), c); f.Key = Vec3.Lerp(new Vec3(.7f, .5f, .34f), new Vec3(.2f, .24f, .36f), c); f.KeyDir = new Vec3(.7f, -.4f, .55f);
            f.Sky(Sky("sky_dawn")); if (!Layers(f)) { f.Layer("clouds_far", Travel * .05f, 130); f.Layer("mountains_far", Travel * .12f, 92); f.Layer("forest_far", Travel * .3f, 60); f.Layer("forest_near", Travel * .55f, 60); } EffectsBehind(f);
            int first = MathX.Floor(Travel / 32); for (int i = first; i < first + 22; i++) f.Sprite("forest_tiles", "floor_" + MathX.Mod(i, 4) + "0", i * 32 - Travel, Ground);
            foreach (var o in Lives) if (!o.Storm)
            {
                var s = G.Content.Sheet(o.Sheet); if (!o.Flies) f.Shadow(o.X, o.Y, 60); f.Sprite(s, s.At(o.Clip, o.Still != Data.wake ? o.Seed : t + o.Seed), o.X, o.Y, true); if (o.Still && !Data.wake) f.Dye(new Vec3(.5f, .58f, .72f));
                if (Data.wake && !o.Still) f.Dye(new Vec3(.5f, .58f, .72f)); if (!o.Still) { float a = t * 3 + o.Seed; f.Glow(o.X, o.Y - 18, 34, 0xa8f0ff, .22f + .12f * MathX.Sin(a)); if (o.Breath < 1) for (int i = 0; i < 12; i++) { float k = (i / 12f + t * 2) % 1; f.Rect(MathX.Lerp(o.X, X, k), MathX.Lerp(o.Y - 18, Y, k) + MathX.Sin(k * 9 + t * 8) * 6, 3, 2, 0xe8ffff); } }
            }
            foreach (var o in Lives) if (o.Storm) { f.Sprite("clouds", "storm_" + o.Look, o.X, o.Y); if (MathX.Sin(t * 5 + o.Seed) > .6f) { Lightning.Draw(f, o.X - 10, o.Y + 14, o.X + 4, o.Y + 46, (int)(t * 14)); f.Light(o.X, o.Y + 10, 100, .8f, 1.1f, 2); } }
            for (int j = -3; j <= 3; j++) for (int i = 0; i < 26; i++) { if (MathX.Mod(i + j * 3 + (int)(t * 16), 9) > 5 - Math.Abs(j)) continue; f.Rect(X - 30 - i * 5, Y + 6 + MathX.Sin(i * .22f - t * 6) * 9 + j * 6, 5, Math.Abs(j) < 2 ? 2 : 1, j % 2 != 0 ? 0x7fd8e8 : 0xe8ffff, 1 - i / 28f); }
            FallStage.Hold(f, X, Y, t, 1); if (Safe <= 0 || MathX.Mod((int)(Safe * 16), 2) == 0) { if (Data.wake) f.Clip(G.Hero.sheet, "fly", t, X, Y + 32); else f.Sprite("hanuman_asleep", "lie", X, Y + 14 + MathX.Sin(t * 2.2f) * 3); }
            G.DrawSparks(f); f.Tint = Vec3.Lerp(Vec3.One, new Vec3(.8f, .88f, 1.02f), c); f.Fade = MathX.Clamp((leave - 4.2f) * 1.4f);
        }
    }

    /// <summary>The cave where Vayu holds his breath beside his child. Each of "lines" waits for a button.</summary>
    [Named("cave")]
    public sealed class CaveStage : Stage
    {
        int line; float shown;
        protected override void Enter() { line = 0; shown = 0; if (Data.lines.Count > 0) G.Say(Data.lines[0]); }
        public override void Step(Intent input, float dt) { shown += dt; if (!input.Any || shown < .3f) return; shown = 0; line++; if (line < Data.lines.Count) G.Say(Data.lines[line]); else Done = true; }
        public override void Draw(Frame f)
        {
            float t = G.Time, still = MathX.Clamp((line + 1f) / Math.Max(1, Data.lines.Count)); f.Ambient = new Vec3(.34f, .34f, .52f); f.Key = new Vec3(.1f, .1f, .16f); f.KeyDir = new Vec3(.5f, -.4f, .6f); f.Sky(Sky("sky_high"));
            f.Sprite("rocks", "back", 0, 0); f.Dye(new Vec3(.4f, .4f, .5f));
            EffectsBehind(f); f.Sprite("rocks", "cave", 0, 0);
            // The child shines in the dark cave.
            f.Glow(320, 226, 130, 0xffb050, .32f + MathX.Sin(t * 1.2f) * .04f); f.Light(320, 214, 330, 1.05f, .74f, .4f, 60); f.Light(320, 180, 160, .35f, .25f, .15f, 40);
            f.Shadow(320, 252, 84); f.Sprite("hanuman_asleep", "lie", 320, 254); FallStage.Hold(f, 320, 230, t * MathX.Lerp(1, .15f, still), MathX.Lerp(1, .45f, still));
            if (shown > 1 && t % 1 < .7f) f.Text(G.Touch ? "TAP" : "SPACE", 628, 298, 0xffffff, 1);
        }
    }
}
