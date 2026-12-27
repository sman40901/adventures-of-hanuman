using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>What every stage shares: the player's progress, messages, sound requests, particles and screen effects.</summary>
    public sealed class GameContext
    {
        public readonly ContentDb Content; public readonly Random Rng;
        public readonly List<string> Sounds = new List<string>(); public string Music = "";
        public int Strength, Gems, Food, Falls; public float Time, PlayTime, Shake, Flash;
        public string Message = ""; public float MessageTime; public bool Touch, ReduceMotion, MenuOpen;
        /// <summary>Whether another chapter follows the one being played.</summary>
        public bool MoreToCome;
        public readonly List<string> Bag = new List<string>();   // pictures of carried items, for the status panel
        struct Spark { public float X, Y, Vx, Vy, Life, Gravity; public int Color, Size; }
        readonly List<Spark> sparks = new List<Spark>();
        public static readonly int[] Dust = { 0xb98a58, 0x80543f, 0xefd09a }, Fire = { 0xffd040, 0xff8a1c, 0xfffbd0 }, Stone = { 0x8b909e, 0x565b70, 0xcdd0cc }, Blood = { 0xb5341f, 0xff5a50 };

        public GameContext(ContentDb content, int seed = 1) { Content = content; Hero = content.Hero; Rng = new Random(seed); Panel = Registry.Panels.Make(content.PanelName); NewGame(); }
        /// <summary>The status panel in use. Levels keep clear of the part of the screen it covers.</summary>
        public readonly Panel Panel; public int PlayHeight => Frame.Height - Panel.Height;
        /// <summary>How Hanuman is in this part of the story: the child, the grown one, with or without his strength.</summary>
        public HeroData Hero;
        /// <summary>What the player's name unlocked, or the plain rules.</summary>
        public PowerData Power = new PowerData();
        /// <summary>How hard a blow of Hanuman's lands.</summary>
        public int HeroDamage => Scaled(Hero.damage, Power.damageDealt);
        /// <summary>Takes strength from Hanuman. False if the blow did nothing, so that he does not flinch either.</summary>
        public bool Harm(int damage) { int n = Scaled(damage, Power.damageTaken); Strength = Math.Max(0, Strength - n); return n > 0; }
        // Whole numbers, and anything above nothing counts for at least one.
        static int Scaled(int n, float times) => n <= 0 || times <= 0 ? 0 : Math.Max(1, MathX.Round(n * times));
        public void NewGame() { Strength = Hero.strength; Gems = Food = 0; PlayTime = 0; Bag.Clear(); sparks.Clear(); Message = ""; }
        public float Random(float a = 0, float b = 1) => a + (float)Rng.NextDouble() * (b - a);
        public void Say(string t) { if (Message == t || string.IsNullOrEmpty(t)) return; if (Time < held) { waiting = t; return; } Message = t; MessageTime = Time; }
        /// <summary>Says something that nothing else may cover for a while. What is said meanwhile comes after it.</summary>
        public void Insist(string t, float seconds) { held = 0; Message = ""; Say(t); held = Time + seconds; waiting = null; }
        public void Release() { held = 0; waiting = null; }
        float held; string waiting;
        public void Play(string sound) => Sounds.Add(sound);
        public void Heal(int n) => Strength = Math.Min(Hero.strength, Strength + n);
        public void Burst(float x, float y, int n, int[] colors, float speed = 120, float gravity = 300) { for (int i = 0; i < n; i++) { float a = Random(0, MathX.Tau), v = speed * Random(.25f); sparks.Add(new Spark { X = x, Y = y, Vx = MathX.Cos(a) * v, Vy = MathX.Sin(a) * v, Life = Random(.3f, .8f), Color = colors[i % colors.Length], Gravity = gravity, Size = Random() < .4f ? 2 : 1 }); } }
        public void ClearSparks() => sparks.Clear();
        public void Step(float dt)
        {
            Time += dt; if (waiting != null && Time >= held) { string t = waiting; waiting = null; Say(t); } Shake = Math.Max(0, Shake - dt); Flash = Math.Max(0, Flash - dt * 1.7f);
            for (int i = sparks.Count - 1; i >= 0; i--) { var p = sparks[i]; p.Life -= dt; p.X += p.Vx * dt; p.Y += p.Vy * dt; p.Vy += p.Gravity * dt; if (p.Life <= 0) sparks.RemoveAt(i); else sparks[i] = p; }
        }
        public void DrawSparks(Frame f, float camX = 0, float camY = 0) { foreach (var p in sparks) f.Rect(p.X - camX, p.Y - camY, p.Size, p.Size, p.Color); }
    }
}
