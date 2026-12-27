namespace Hanuman.Core
{
    /// <summary>
    /// Anything placed in a level. To add a new kind of thing, subclass this, give it a [Named("...")]
    /// and use that name as "type" in a level file. X, Y is its anchor in level pixels, y down.
    /// </summary>
    public abstract class Entity
    {
        public EntityData Data; public float X, Y, Age; public int Dir = 1; public bool Gone;
        /// <summary>True if it is drawn behind the stonework, like doors that slide up into it.</summary>
        public virtual bool Behind => false;
        /// <summary>Places the thing. The default stands it at the bottom centre of its cell.</summary>
        public virtual void Spawn(PlatformStage w) { X = Data.x * Tile.Size + 16; Y = (Data.y + 1) * Tile.Size; }
        public virtual void Step(PlatformStage w, float dt) { }
        /// <summary>x, y is where the anchor lands on screen.</summary>
        public virtual void Draw(Frame f, PlatformStage w, float x, float y) { }
        /// <summary>Whether it blocks movement at a point.</summary>
        public virtual bool Blocks(float x, float y) => false;
        /// <summary>Called when a thrown stone is at x, y. Return true to use the stone up.</summary>
        public virtual bool Struck(PlatformStage w, Shot s) => false;
        /// <summary>Switched for good, like a pulled lever or an opened door. A save remembers it and sets it again on loading.</summary>
        public virtual bool On { get => false; set { } }
        protected bool HeroNear(PlatformStage w, float dx, float dy) => MathX.Abs(w.Hero.X - X) < dx && MathX.Abs(w.Hero.Y - Y) < dy;
    }

    /// <summary>A stone thrown by Hanuman or a bolt sent by an enemy.</summary>
    public sealed class Shot { public float X, Y, Vx, Vy, Gravity, Spin; public int Damage = 1; public string Clip; public bool Gone; }
}
