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
        float rest; public readonly Helper Helper;

        public GameFlow(ContentDb content, int seed = 1) { G = new GameContext(content, seed); Helper = new Helper(G); GoTo(0, 0); }

        public void GoTo(int chapter, int index)
        {
            var all = G.Content.Chapters; if (all.Count == 0) throw new ContentException("There is no chapter to play");
            if (chapter >= all.Count) chapter = 0; if (index >= all[chapter].stages.Count) { chapter = (chapter + 1) % all.Count; index = 0; }
            var d = all[chapter].stages[index]; int full = G.Hero.strength; G.Hero = G.Content.HeroOf(!string.IsNullOrEmpty(d.hero) ? d.hero : all[chapter].hero); if (G.Hero.strength != full) G.Strength = Math.Max(1, MathX.Round(G.Strength * G.Hero.strength / (float)full));
            if (chapter != Chapter && index == 0) G.Strength = G.Hero.strength; // a new chapter begins rested
            Chapter = chapter; Index = index; rest = 0; G.Release(); G.MoreToCome = chapter + 1 < all.Count; G.ClearSparks();
            Stage = Registry.Stages.Make(d.type); if (!string.IsNullOrEmpty(d.music)) G.Music = d.music; Stage.Begin(G, d); G.Say(d.text);
        }

        /// <summary>Starts the story from the beginning, after the title.</summary>
        public void Begin() { G.NewGame(); GoTo(0, 0); if (Stage.IsFront) GoTo(0, 1); }

        /// <summary>The game as it is now, ready to be written to disk.</summary>
        public SaveData Save()
        {
            var c = G.Content.Chapters[Chapter]; var d = c.stages[Index]; string level = !string.IsNullOrEmpty(d.level) && G.Content.Levels.TryGetValue(d.level, out var l) ? l.title : "";
            var s = new SaveData { chapter = c.id ?? "", stage = Index, stageType = d.type ?? "", level = d.level ?? "", place = !string.IsNullOrEmpty(d.title) ? d.title : !string.IsNullOrEmpty(level) ? level : c.title ?? "", strength = G.Strength > 0 ? G.Strength : G.Hero.strength, gems = G.Gems, food = G.Food, playTime = G.PlayTime };
            Stage.Remember(s.state); return s;
        }
        /// <summary>Goes on from a save. If the stage was moved since, it is looked for; if it is gone, its chapter starts over.</summary>
        public void Load(SaveData s)
        {
            var all = G.Content.Chapters; int c = Math.Max(0, all.FindIndex(x => x.id == s.chapter)); var stages = all[c].stages; bool Same(StageData d) => (d.type ?? "") == s.stageType && (d.level ?? "") == s.level;
            int i = s.stage >= 0 && s.stage < stages.Count && Same(stages[s.stage]) ? s.stage : stages.FindIndex(Same); bool found = i >= 0; G.NewGame(); GoTo(c, found ? i : 0); if (Stage.IsFront) GoTo(c, Index + 1);
            G.Strength = MathX.Clamp(s.strength, 1, G.Hero.strength); G.Gems = s.gems; G.Food = s.food; G.PlayTime = s.playTime; if (found && s.state != null && s.state.used) Stage.Restore(s.state);
        }

        public void Step(Intent input)
        {
            if (Paused) return; G.Step(Dt);
            if (rest > 0) { rest -= Dt; if (rest <= 0) { G.Strength = G.Hero.strength; G.ClearSparks(); Stage.Retry(); } return; }
            Stage.Time += Dt; int before = G.Falls; Stage.Step(input, Dt); Stage.StepEffects(Dt); if (G.Falls != before) Helper.Fell(); Helper.Step(Stage, input, Dt);
            if (G.Strength <= 0) { rest = 2.2f; Helper.Fell(); } else if (Stage.Done) GoTo(Chapter, Index + 1);
        }

        public void Draw(Frame f)
        {
            f.Clear(); f.Time = G.Time % 600; f.Flash = G.Flash * (G.ReduceMotion ? .3f : 1);
            if (G.Shake > 0 && !G.ReduceMotion) { f.ShakeX = MathX.Round(G.Random(-7, 7) * G.Shake); f.ShakeY = MathX.Round(G.Random(-7, 7) * G.Shake); }
            Stage.Draw(f); Helper.Draw(f); Stage.EffectsInFront(f); if (Stage.ShowPanel) G.Panel.Draw(f, G, Stage);
            if (Resting) { f.Tint = new Vec3(.35f, .3f, .45f); f.Text("CATCH YOUR BREATH, LITTLE ONE", 320, 130, 0xffffff, .5f, 32); }
        }
    }

    /// <summary>One part of a chapter: a level, a flight, a cutscene, a title. Subclass it and give it a name to add a new kind.</summary>
    public abstract class Stage
    {
        protected GameContext G; protected StageData Data; public float Time; public bool Done { get; protected set; }
        public virtual bool ShowPanel => true;
        /// <summary>The front page, where the main menu opens instead of the game going on.</summary>
        public virtual bool IsFront => false;
        /// <summary>Where the player has got to, in any words: somewhere new means getting on. Null where nobody can be stuck.</summary>
        public virtual string Whereabouts => null;
        /// <summary>What Vayu says here, first a hint and then the exact way, and which way he blows.</summary>
        public virtual string Help(bool exact, out float dx, out float dy) { dx = dy = 0; return Data.hints.Count == 0 ? null : Data.hints[exact ? Data.hints.Count - 1 : 0]; }
        /// <summary>Where Hanuman is on the screen, for the wind to start from.</summary>
        public virtual float HelpX => 320; public virtual float HelpY => 150;
        /// <summary>Whether a game can be saved here.</summary>
        public virtual bool CanSave => true;
        /// <summary>Writes down what is needed to continue here, and sets "used". A stage that does not starts from its beginning when loaded.</summary>
        public virtual void Remember(StageSave s) { }
        /// <summary>Continues from what Remember wrote. Called right after the stage began.</summary>
        public virtual void Restore(StageSave s) { }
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
        protected bool Layers(Frame f) { foreach (var p in Data.layers) f.Layer(p.image, G.Time * p.drift + ViewX * p.depth, p.y, p.dark); return Data.layers.Count > 0; }
        protected virtual void Enter() { }
        public abstract void Step(Intent input, float dt);
        public abstract void Draw(Frame f);
        /// <summary>Called after the player ran out of strength and rested.</summary>
        public virtual void Retry() { Time = 0; Enter(); }
    }
}
