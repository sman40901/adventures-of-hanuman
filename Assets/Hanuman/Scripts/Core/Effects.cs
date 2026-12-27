using System;

namespace Hanuman.Core
{
    /// <summary>
    /// Air and light around the game: dust, mist, light through windows. It never touches the rules, so adding or removing one cannot break a level.
    /// Subclass it, give it a name and list that name under "effects" in a level or stage.
    /// </summary>
    public abstract class Effect
    {
        protected GameContext G; protected Stage Stage; protected float Time;
        public void Begin(GameContext g, Stage s) { G = g; Stage = s; Enter(); }
        protected virtual void Enter() { }
        public virtual void Step(float dt) => Time += dt;
        /// <summary>Drawn after the back walls and before the stonework. Only levels have such a place.</summary>
        public virtual void Behind(Frame f) { }
        /// <summary>Drawn over everything except the status panel.</summary>
        public virtual void InFront(Frame f) { }
        /// <summary>A fixed random number from 0 to 1 for a number.</summary>
        protected static float Rnd(int i) { uint h = (uint)i * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h & 0xffffff) / 16777216f; }
        /// <summary>Folds a position into a strip, so a few specks fill an endless level.</summary>
        protected static float Wrap(float v, float size) => v - (float)Math.Floor(v / size) * size;
    }

    /// <summary>Motes drifting in the light.</summary>
    [Named("dust")] public sealed class DustEffect : Effect
    {
        public override void InFront(Frame f)
        {
            for (int i = 0; i < 46; i++)
            {
                float depth = .7f + Rnd(i * 5) * .7f, x = Wrap(Rnd(i * 5 + 1) * 700 + MathX.Sin(Time * .3f + i) * 22 - Time * 5 * depth - Stage.ViewX * depth, 700) - 30, y = Wrap(Rnd(i * 5 + 2) * 380 + MathX.Sin(Time * .4f + i * 2) * 14 + Time * 3 - Stage.ViewY * depth, 380) - 20;
                float shine = .5f + .5f * MathX.Sin(Time * (.6f + Rnd(i * 5 + 3)) + i * 3); f.Glow(x, y, 2 + depth * 2, 0xffd8a0, .16f + shine * .4f); if (shine > .5f) f.Stretch("pixel", x - .5f, y - .5f, 1, 1, 0xffe8c0, shine * .5f);
            }
        }
    }

    /// <summary>Sparks rising from below, for fire and the heat near the sun.</summary>
    [Named("embers")] public sealed class EmberEffect : Effect
    {
        public override void InFront(Frame f)
        {
            for (int i = 0; i < 38; i++)
            {
                float speed = 16 + Rnd(i * 7) * 34, x = Wrap(Rnd(i * 7 + 1) * 700 + MathX.Sin(Time * 1.3f + i) * 12 - Time * speed * 1.4f - Stage.ViewX, 700) - 30, y = 380 - Wrap(Rnd(i * 7 + 2) * 400 + Time * speed, 400), k = .4f + .6f * MathX.Sin(Time * 5 + i * 4) * MathX.Sin(Time * 5 + i * 4);
                f.Glow(x, y, 5, 0xff7a20, k * .5f); f.Stretch("pixel", x - 1, y - .5f, Rnd(i * 7 + 3) < .4f ? 2 : 1, 1, 0xffd070, k);
            }
        }
    }

    /// <summary>Low banks of mist sliding past at two depths.</summary>
    [Named("mist")] public sealed class MistEffect : Effect
    {
        void Bank(Frame f, float depth, float speed, float y, float h, int rgb, float alpha) { const float w = 320; float x = -Wrap(Stage.ViewX * depth + Time * speed, w); for (; x < Frame.Width; x += w) f.Stretch("mist", x, y, w, h, rgb, alpha); }
        public override void Behind(Frame f) { float up = Stage.ViewY * .2f; Bank(f, .5f, 7, 200 - up * .5f, 130, 0xc07890, .3f); }
        public override void InFront(Frame f) { Bank(f, 1.15f, 13, 238, 90, 0x9080b0, .17f); }
    }

    /// <summary>Slanting beams through every window of the level.</summary>
    [Named("shafts")] public sealed class ShaftEffect : Effect
    {
        public override void Behind(Frame f)
        {
            if (!(Stage is PlatformStage p)) return; int i = 0;
            foreach (var d in p.Level.entities) if (d.type == "decor" && d.sprite == "window") { i++; float x = d.x * Tile.Size - Stage.ViewX, y = d.y * Tile.Size - Stage.ViewY; f.Stretch("shaft", x - 74, y + 34, 112, 128, 0xffa860, .75f + MathX.Sin(Time * .5f + i * 2) * .1f); f.Glow(x + 20, y + 62, 46, 0xff9a50, .28f); }
        }
    }

    /// <summary>Broad beams of early light falling through a forest roof.</summary>
    [Named("beams")] public sealed class BeamEffect : Effect
    {
        public override void Behind(Frame f)
        {
            const float gap = 190, depth = .8f; float shift = Stage.ViewX * depth; int first = MathX.Floor(shift / gap) - 1;
            for (int i = first; i < first + 6; i++) { if (Rnd(i * 5 + 2) < .35f) continue; float x = i * gap + Rnd(i * 5) * 90 - shift, w = 110 + Rnd(i * 5 + 1) * 90; f.Stretch("shaft", x, -30, w, 340, 0xffd890, .38f + MathX.Sin(Time * .4f + i * 2) * .12f); }
        }
    }

    /// <summary>Leaves that come loose and sail down.</summary>
    [Named("leaves")] public sealed class LeafEffect : Effect
    {
        static readonly int[] Colours = { 0x8fae3a, 0xc9a23a, 0x6b8f34, 0xb8702c };
        public override void InFront(Frame f)
        {
            for (int i = 0; i < 16; i++)
            {
                float depth = .8f + Rnd(i * 6) * .5f, sway = MathX.Sin(Time * (.9f + Rnd(i * 6 + 1)) + i * 2), x = Wrap(Rnd(i * 6 + 2) * 700 + sway * 20 - Time * 9 - Stage.ViewX * depth, 700) - 30, y = Wrap(Rnd(i * 6 + 3) * 380 + Time * (15 + Rnd(i * 6 + 4) * 14) - Stage.ViewY * depth, 380) - 20;
                f.Stretch("pixel", x, y, 1.5f + MathX.Abs(sway) * 2.5f, 1.5f, Colours[i % 4], .9f);
            }
        }
    }

    /// <summary>Dark leaves and vines close to the eye, moving faster than the level.</summary>
    [Named("foreground")] public sealed class ForegroundEffect : Effect
    {
        public override void InFront(Frame f)
        {
            if (!G.Content.Sheets.TryGetValue("foreground", out var s) || s.clips.Count == 0) return; const float gap = 210, depth = 1.4f; float shift = Stage.ViewX * depth; int first = MathX.Floor(shift / gap) - 1;
            for (int i = first; i < first + 7; i++)
            {
                if (Rnd(i * 3 + 9) < .3f) continue; bool hang = MathX.Mod(i, 2) == 0; var c = s.Clip(hang ? "hang" : "grow"); if (c == null || c.frames.Count == 0) continue; float x = i * gap + Rnd(i * 3) * 120 - shift + MathX.Sin(Time * .8f + i) * 1.5f;
                f.Sprite(s, s.Step(c.name, (int)(Rnd(i * 3 + 1) * 97)), x, hang ? -2 - Rnd(i * 3 + 2) * 20 : G.PlayHeight + 6 + Rnd(i * 3 + 2) * 10, Rnd(i * 3 + 4) < .5f, 1, true);
            }
        }
    }
}
