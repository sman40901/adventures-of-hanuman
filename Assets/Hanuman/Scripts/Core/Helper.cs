using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>
    /// Vayu, the wind, watches over his son. When the player gets nowhere new for a while, or falls again and again in the same place, he says something and blows the way they should go.
    /// First a hint, later the exact way. All times and words are in Config/help.json; the hints themselves are in the level and chapter files.
    /// </summary>
    public sealed class Helper
    {
        readonly GameContext g; readonly HashSet<string> seen = new HashSet<string>(); Stage stage; float still, idle, blow, dx, dy; int falls, step; HelpData Data => g.Content.Help;
        public Helper(GameContext context) { g = context; }
        /// <summary>How long the player has been getting nowhere, in seconds, and how many hints were given since.</summary>
        public float Still => still; public int Given => step; public bool Blowing => blow > 0;
        void Start(Stage s) { stage = s; seen.Clear(); still = idle = blow = 0; falls = step = 0; }
        /// <summary>He fell, or ran out of strength.</summary>
        public void Fell() => falls++;
        public void Step(Stage s, Intent input, float dt)
        {
            if (s != stage) Start(s); blow -= dt; if (blow > 0) s.Help(true, out dx, out dy); // the wind turns with him
             string at = s.Whereabouts; if (Data.first <= 0 || at == null) return;
            idle = input.Any || input.X != 0 || input.Y != 0 || input.ActionHeld || input.JumpHeld ? 0 : idle + dt; if (idle > Data.idle) return; // nobody is playing
            if (seen.Add(at)) { still = 0; falls = step = 0; return; }
            still += dt; if (step == 0 && (still >= Data.first || falls >= Data.falls)) Speak(false); else if (step > 0 && still >= Data.exact + (step - 1) * Data.again) Speak(true);
        }
        void Speak(bool exact)
        {
            string t = stage.Help(exact, out dx, out dy); step++; falls = 0; if (string.IsNullOrEmpty(t)) t = Data.nothing; g.Insist(Data.name + ": " + t, 7); blow = Data.blows; g.Play("wind");
        }
        /// <summary>The wind itself: from Hanuman towards where he should go, or around him where there is no way to show.</summary>
        public void Draw(Frame f)
        {
            if (blow <= 0 || stage == null) return; float x0 = stage.HelpX, y0 = stage.HelpY, l = MathX.Len(dx, dy), a = MathX.Clamp(blow) * MathX.Clamp((Data.blows - blow) * 2), t = g.Time; bool way = l > 1; float ux = way ? dx / l : 1, uy = way ? dy / l : 0, far = way ? MathX.Clamp(l, 90, 250) : 0;
            f.Glow(x0, y0, 54, 0x7fd8e8, .3f * a);
            for (int i = 0; i < 54; i++)
            {
                float k = (i / 54f + t * .42f) % 1, side = (i % 7 - 3) * 7 + MathX.Sin(k * 7 + i % 7 + t * 2) * 7, x, y, vx = ux, vy = uy;
                if (way) { x = x0 + ux * (14 + k * far) - uy * side; y = y0 + uy * (14 + k * far) + ux * side; } else { float w = k * MathX.Tau; vx = -MathX.Sin(w); vy = MathX.Cos(w) * .6f; x = x0 + MathX.Cos(w) * (40 + side * .5f); y = y0 + MathX.Sin(w) * (26 + side * .3f); }
                float fade = a * (way ? MathX.Sin(k * MathX.Tau / 2) : .8f); for (int j = 0; j < 4; j++) f.Rect(x + vx * j * 3, y + vy * j * 3, 3, i % 7 == 3 ? 2 : 1, i % 2 == 0 ? 0xe8ffff : 0x7fd8e8, fade);
            }
            if (way) for (int i = 0; i < 3; i++) { float k = (i / 3f + t * .5f) % 1; Head(f, x0 + ux * (20 + k * far), y0 + uy * (20 + k * far), ux, uy, a * MathX.Sin(k * MathX.Tau / 2)); }
        }
        static void Head(Frame f, float x, float y, float ux, float uy, float a) { for (int s = -1; s <= 1; s += 2) for (int j = 0; j < 7; j++) f.Rect(x - ux * j * 1.6f - uy * s * j * 1.4f, y - uy * j * 1.6f + ux * s * j * 1.4f, 2, 2, 0xffffff, a); }
    }

    /// <summary>Config/help.json: when Vayu helps, and his words. "first" 0 turns him off.</summary>
    [Serializable] public class HelpData
    {
        public string name = "VAYU";
        /// <summary>Seconds without getting anywhere new until the first hint, until he says the exact way, and between repeats. "falls": so many falls in one place bring the first hint at once. "idle": after this long without a key the clock stands still. "blows": how long the wind shows the way.</summary>
        public float first = 120, exact = 300, again = 60, idle = 20, blows = 10; public int falls = 4;
        public string nothing = "I am with you, my son. Try once more.";
        /// <summary>The pieces an exact way is put together from.</summary>
        public string left = "go left", right = "go right", upLeft = "jump up on the left", upRight = "jump up on the right", climbUp = "climb the ladder up", climbDown = "climb the ladder down", lever = "press UP at the lever", crawl = "hold DOWN to be small and go through", fight = "win the fight", one = "something is still left there", then = ", then ";
    }
}
