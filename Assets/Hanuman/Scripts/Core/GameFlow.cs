using System;

namespace Hanuman.Core
{
    /// <summary>
    /// The whole game from the outside: call Step with the player's intent at a fixed rate, then Draw.
    /// It plays the stages of each chapter in order and handles running out of strength.
    /// </summary>
    public sealed class GameFlow
    {
        public const float Dt = 1f / 60;
        public readonly GameContext G; public Stage Stage { get; private set; }
        public int Chapter { get; private set; } public int Index { get; private set; }
        public bool Resting => rest > 0; public bool Paused;
        float rest;

        public GameFlow(ContentDb content, int seed = 1) { G = new GameContext(content, seed); GoTo(0, 0); }

        public void GoTo(int chapter, int index)
        {
            var all = G.Content.Chapters; if (all.Count == 0) throw new ContentException("There is no chapter to play");
            if (chapter >= all.Count) chapter = 0; if (index >= all[chapter].stages.Count) { chapter = (chapter + 1) % all.Count; index = 0; }
            Chapter = chapter; Index = index; rest = 0; G.ClearSparks(); var d = all[chapter].stages[index];
            Stage = Registry.Stages.Make(d.type); if (!string.IsNullOrEmpty(d.music)) G.Music = d.music; Stage.Begin(G, d); G.Say(d.text);
        }

        public void Step(Intent input)
        {
            if (Paused) return; G.Step(Dt);
            if (rest > 0) { rest -= Dt; if (rest <= 0) { G.Strength = G.Content.Hero.strength; G.ClearSparks(); Stage.Retry(); } return; }
            Stage.Time += Dt; Stage.Step(input, Dt); Stage.StepEffects(Dt);
            if (G.Strength <= 0) rest = 2.2f; else if (Stage.Done) GoTo(Chapter, Index + 1);
        }

        public void Draw(Frame f)
        {
            f.Clear(); f.Time = G.Time % 600; f.Flash = G.Flash * (G.ReduceMotion ? .3f : 1);
            if (G.Shake > 0 && !G.ReduceMotion) { f.ShakeX = MathX.Round(G.Random(-7, 7) * G.Shake); f.ShakeY = MathX.Round(G.Random(-7, 7) * G.Shake); }
            Stage.Draw(f); Stage.EffectsInFront(f); if (Stage.ShowPanel) G.Panel.Draw(f, G, Stage);
            if (Resting) { f.Tint = new Vec3(.35f, .3f, .45f); f.Text("CATCH YOUR BREATH, LITTLE ONE", 320, 130, 0xffffff, .5f, 32); }
            if (Paused) { f.Tint = new Vec3(.35f, .3f, .45f); f.Text("PAUSED", 320, 140, 0xffffff, .5f, 32); }
        }
    }

    /// <summary>One part of a chapter: a level, a flight, a cutscene, a title. Subclass it and give it a name to add a new kind.</summary>
    public abstract class Stage
    {
        protected GameContext G; protected StageData Data; public float Time; public bool Done { get; protected set; }
        public virtual bool ShowPanel => true;
        /// <summary>A second bar under strength: how full it is, its dark and light colours. Full below zero hides it.</summary>
        public virtual float Meter(out int dark, out int light) { dark = light = 0; return -1; }
        public void Begin(GameContext g, StageData data) { G = g; Data = data; Enter(); if (G.Content.Look.effects) foreach (var n in EffectNames) { var e = Registry.Effects.Make(n); e.Begin(G, this); effects.Add(e); } }
        readonly System.Collections.Generic.List<Effect> effects = new System.Collections.Generic.List<Effect>();
        protected virtual System.Collections.Generic.List<string> EffectNames => Data.effects;
        /// <summary>Where the camera looks, for things that move with the scenery.</summary>
        public virtual float ViewX => 0; public virtual float ViewY => 0;
        public void StepEffects(float dt) { foreach (var e in effects) e.Step(dt); }
        protected void EffectsBehind(Frame f) { foreach (var e in effects) e.Behind(f); }
        public void EffectsInFront(Frame f) { foreach (var e in effects) e.InFront(f); }
        /// <summary>The sky named in the chapter file, or the stage's own.</summary>
        protected string Sky(string own) => string.IsNullOrEmpty(Data.sky) ? own : Data.sky;
        /// <summary>Draws the backdrop layers from the chapter file. False if it has none and the stage should draw its own.</summary>
        protected bool Layers(Frame f) { foreach (var p in Data.layers) f.Layer(p.image, G.Time * p.drift + ViewX * p.depth, p.y); return Data.layers.Count > 0; }
        protected virtual void Enter() { }
        public abstract void Step(Intent input, float dt);
        public abstract void Draw(Frame f);
        /// <summary>Called after the player ran out of strength and rested.</summary>
        public virtual void Retry() { Time = 0; Enter(); }
    }
}
