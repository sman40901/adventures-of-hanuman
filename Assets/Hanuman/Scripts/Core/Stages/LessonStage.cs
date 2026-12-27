using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>
    /// The Sun teaches Hanuman, who flies backwards before the chariot so that he can face his teacher. The Sun gives a verse as a row of signs, and the player says it back with the arrows.
    /// "goal" is the number of verses, each a little longer; "difficulty" how fast they are given. "lines": said after a quarter, half, three quarters and all of them. "text" explains.
    /// </summary>
    [Named("lesson")]
    public sealed class LessonStage : Stage
    {
        // 0 up, 1 right, 2 down, 3 left
        public readonly List<int> Verse = new List<int>(); public int Learned { get; private set; } public int Said { get; private set; } public bool Listening => mode == Mode.Answer;
        enum Mode { Pause, Give, Answer, Leave } Mode mode; float wait, beat, glow, slip; int given, spoken, held = -1, lit = -1; float Pace => .62f / Math.Max(.1f, Data.difficulty);
        static readonly string[] Syllables = { "A", "I", "U", "M" }; static readonly int[] Colours = { 0xffe080, 0xff9a40, 0x70d0ff, 0xff7090 };
        float Day => MathX.Clamp((Learned + (mode == Mode.Leave ? 1 : 0)) / (float)Math.Max(1, Data.goal)); float day;
        public override string Whereabouts => mode == Mode.Leave ? null : $"{Learned}"; public override float HelpX => 176; public override float HelpY => 200;
        public override float Meter(out int dark, out int light) { dark = 0xa06010; light = 0xffd860; return Day; }
        protected override void Enter() { Learned = spoken = 0; day = 0; held = -1; Go(Mode.Pause, 2.4f); }
        void Go(Mode m, float time) { mode = m; wait = time; beat = 0; given = 0; Said = 0; lit = -1; }
        public override void Retry() { int n = Math.Max(0, Learned - 1); base.Retry(); Learned = n; spoken = Learned * 4 / Math.Max(1, Data.goal); }
        public override void Remember(StageSave s) { s.used = mode != Mode.Leave; s.progress = Learned; }
        public override void Restore(StageSave s) { Learned = MathX.Clamp((int)s.progress, 0, Math.Max(0, Data.goal - 1)); spoken = Learned * 4 / Math.Max(1, Data.goal); }
        static int Way(Intent i) => MathX.Abs(i.X) < .5f && MathX.Abs(i.Y) < .5f ? -1 : MathX.Abs(i.X) >= MathX.Abs(i.Y) ? (i.X > 0 ? 1 : 3) : i.Y > 0 ? 2 : 0;

        public override void Step(Intent input, float dt)
        {
            wait -= dt; glow -= dt; slip -= dt; day = MathX.Follow(day, Day, 1.5f, dt); int way = Way(input), press = way != held ? way : -1; held = way;
            switch (mode)
            {
                case Mode.Pause: if (wait > 0) break; Verse.Clear(); int n = 3 + Learned * 5 / Math.Max(1, Data.goal); for (int i = 0; i < n; i++) Verse.Add(G.Rng.Next(4)); Go(Mode.Give, 0); break;
                case Mode.Give: beat -= dt; if (beat > 0) { if (beat < Pace * .3f) lit = -1; break; } if (given >= Verse.Count) { Go(Mode.Answer, 0); break; } lit = Verse[given++]; beat = Pace; G.Play("chip"); break;
                case Mode.Answer:
                    G.PlayTime += dt; if (glow <= 0) lit = -1; if (press < 0) break; lit = press; glow = .3f;
                    if (press != Verse[Said]) { slip = .5f; G.Play("hurt"); G.Shake = .2f; G.Harm(Data.damage); G.Say("SURYA: Not quite. Listen once more."); Go(Mode.Pause, 1.3f); mode = Mode.Give; beat = 1.1f; break; }
                    G.Play("fruit"); G.Burst(196, 150, 8, new[] { Colours[press], 0xffffff }, 120, 0); if (++Said < Verse.Count) break;
                    Learned++; G.Gems += 2; if (Learned % 2 == 0) G.Heal(1); G.Play("wind"); while (spoken < Data.lines.Count && Learned * 4 >= Data.goal * (spoken + 1)) G.Say(Data.lines[spoken++]);
                    Go(Learned >= Data.goal ? Mode.Leave : Mode.Pause, Learned >= Data.goal ? 5 : 1.6f); break;
                default: if (wait <= 0) Done = true; break;
            }
        }

        public override void Draw(Frame f)
        {
            float t = G.Time, d = day, noon = MathX.Sin(d * MathX.Tau / 2); f.Ambient = Vec3.Lerp(new Vec3(.5f, .4f, .52f), new Vec3(.8f, .78f, .8f), noon); f.Key = Vec3.Lerp(new Vec3(1, .56f, .3f), new Vec3(1, .86f, .6f), noon); f.KeyDir = new Vec3(.85f, -.1f, .5f);
            f.Sky(Sky(d < .72f ? "sky_dawn" : "sky_high")); float sy = 170 - noon * 26; f.Sun(486, sy, 104); f.Light(486, sy, 520, 1.1f, .72f, .32f, 90);
            // The world runs away from him: from the mountain of sunrise to the mountain of sunset.
            if (!Layers(f)) { f.Layer("clouds_far", -t * 46, 176); f.Layer("mountains_far", -t * 26, 216); f.Layer("clouds_near", -t * 110, 262); } EffectsBehind(f);
            f.Glow(486, sy, 190, 0xffc050, .55f + MathX.Sin(t * 2) * .06f); if (G.Content.Sheets.TryGetValue("surya", out var s)) { f.Sprite(s, s.At("stand", t), 486, sy + 66 + MathX.Sin(t * 1.6f) * 4); f.Dye(new Vec3(.42f, .34f, .40f)); } // darker, or he is lost before his own sun
            float hx = 176 + (slip > 0 ? MathX.Sin(t * 60) * 5 : 0), hy = 200 + MathX.Sin(t * 2.1f) * 6; f.Clip(G.Hero.sheet, "fly", t, hx, hy + 16); f.Rect(hx + 26, hy - 44, 26, 3, 0xf2e2b8); f.Rect(hx + 26, hy - 41, 26, 11, 0xfff4d8); for (int i = 0; i < 4; i++) f.Rect(hx + 28, hy - 39 + i * 2, 20, 1, 0x9a6a40);
            for (int i = 0; i < 4; i++) { float x = 320 + (i == 1 ? 46 : i == 3 ? -46 : 0), y = 92 + (i == 0 ? -40 : i == 2 ? 40 : 0); Sign(f, i, x, y, lit == i, t); }
            int shownSigns = mode == Mode.Answer || mode == Mode.Leave ? Verse.Count : 0; for (int i = 0; i < shownSigns; i++) { float x = 320 + (i - (shownSigns - 1) / 2f) * 20; bool ok = i < Said || mode == Mode.Leave; f.Rect(x - 6, 170, 12, 5, 0x0c050e); f.Rect(x - 5, 171, 10, 3, ok ? Colours[Verse[i]] : 0x50465a); }
            if (mode == Mode.Give) f.Text("LISTEN", 320, 182, 0xffe9b0, .5f); else if (mode == Mode.Answer) f.Text("SAY IT WITH THE ARROWS", 320, 182, t % .8f < .55f ? 0xffffff : 0xffd040, .5f);
            f.Text("VERSE " + Math.Min(Learned + 1, Math.Max(1, Data.goal)) + " OF " + Data.goal, 320, 8, 0xffe9b0, .5f); G.DrawSparks(f); f.Fade = mode == Mode.Leave ? MathX.Clamp(1.2f - wait) : 0;
        }
        static void Sign(Frame f, int i, float x, float y, bool on, float t)
        {
            int c = Colours[i]; if (on) { f.Glow(x, y, 46, c, 1); f.Glow(x, y, 20, 0xffffff, .8f); } else f.Glow(x, y, 26, c, .3f); f.Rect(x - 17, y - 17, 34, 34, 0x140a18, .55f); int body = on ? 0xffffff : c;
            // An arrow head and its shaft, turned by hand.
            for (int k = 0; k < 9; k++) { int w = k * 2 + 2; if (i == 0) f.Rect(x - w / 2, y - 13 + k, w, 1, body); if (i == 2) f.Rect(x - w / 2, y + 12 - k, w, 1, body); if (i == 1) f.Rect(x + 12 - k, y - w / 2, 1, w, body); if (i == 3) f.Rect(x - 13 + k, y - w / 2, 1, w, body); }
            if (i % 2 == 0) f.Rect(x - 3, i == 0 ? y - 4 : y - 12, 6, 16, body); else f.Rect(i == 1 ? x - 12 : x - 4, y - 3, 16, 6, body); f.Text(Syllables[i], x + 13, y + 5, 0xffe9b0, .5f);
        }
    }
}
