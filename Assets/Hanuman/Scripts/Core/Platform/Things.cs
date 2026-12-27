namespace Hanuman.Core
{
    public abstract class Pickup : Entity
    {
        protected abstract string Image { get; }
        public override void Spawn(PlatformStage w) { X = Data.x * Tile.Size + 16; Y = Data.y * Tile.Size + 18; }
        public override void Step(PlatformStage w, float dt)
        {
            if (MathX.Abs(X - w.Hero.X) >= 20 || MathX.Abs(Y - (w.Hero.Y - 28)) >= 38) return;
            Gone = true; w.G.Play("fruit"); w.G.Burst(X, Y, 9, GameContext.Fire, 80, 0); Take(w); w.G.Say(Data.text);
        }
        protected abstract void Take(PlatformStage w);
        public override void Draw(Frame f, PlatformStage w, float x, float y)
        {
            y += MathX.Round(MathX.Sin(Age * 3 + X) * 1.5f); f.Sprite("items", Image, x, y);
            if (MathX.Mod(MathX.Floor(Age * 5 + X), 9) == 0) { f.Rect(x - 2, y - 5, 5, 1, 0xffffff); f.Rect(x, y - 7, 1, 5, 0xffffff); }
        }
    }
    [Named("gem")] public sealed class Gem : Pickup { protected override string Image => "gem"; protected override void Take(PlatformStage w) => w.G.Gems++; }
    [Named("ruby")] public sealed class Ruby : Pickup { protected override string Image => "ruby"; protected override void Take(PlatformStage w) => w.G.Gems += 5; }
    [Named("mango")] public sealed class Mango : Pickup
    {
        static readonly string[] Lines = { "A mango! He is still hungry.", "Another mango. His belly growls.", "Gone in one bite. Still hungry!" };
        protected override string Image => "mango"; protected override void Take(PlatformStage w) { w.G.Food++; w.G.Heal(1); w.G.Say(Lines[w.G.Food % 3]); }
    }
    /// <summary>A carried item. A barrier whose "needs" is this item's id opens when Hanuman walks up to it.</summary>
    [Named("key")] public sealed class KeyItem : Pickup
    {
        protected override string Image => string.IsNullOrEmpty(Data.sprite) ? "key" : Data.sprite;
        protected override void Take(PlatformStage w) { w.Items[Data.id] = Image; w.G.Bag.Add(Image); }
        public override void Draw(Frame f, PlatformStage w, float x, float y) { base.Draw(f, w, x, y); f.Light(x, y, 70, 1, .8f, .3f); }
    }

    /// <summary>Pulled with UP or by hitting it with a stone. Opens every barrier whose "needs" is this lever's id.</summary>
    [Named("lever")] public sealed class Lever : Entity
    {
        bool on; public override bool On { get => on; set => on = value; }
        public override void Step(PlatformStage w, float dt) { if (!on && HeroNear(w, 26, 8)) { w.G.Say(string.IsNullOrEmpty(w.LeverHint) ? "A lever. Throw a stone or press UP." : w.LeverHint); if (w.Hero.WantsUp) Pull(w); } }
        public override bool Struck(PlatformStage w, Shot s) { if (on || MathX.Len(s.X - X, s.Y - Y + 16) > 18) return false; Pull(w); return true; }
        void Pull(PlatformStage w) { on = true; w.Signals.Add(Data.id); w.G.Play("gate"); w.G.Shake = .5f; w.G.Say(string.IsNullOrEmpty(Data.text) ? "Stone grinds far below. A door has opened." : Data.text); }
        public override void Draw(Frame f, PlatformStage w, float x, float y) => f.Sprite("items", on ? "lever_on" : "lever_off", x, y - 2);
    }

    /// <summary>A stone door that slides up. "needs" names the lever or key that opens it; "text" is shown while it is shut.</summary>
    [Named("barrier")] public sealed class Barrier : Entity
    {
        const int Height = 128; float open; bool opening;
        public override bool Behind => true; public override bool On { get => opening; set { opening = value; open = value ? 1 : 0; } }
        public override void Spawn(PlatformStage w) { X = Data.x * Tile.Size + 3; Y = Data.y * Tile.Size; }
        public override void Step(PlatformStage w, float dt)
        {
            if (opening) { open = MathX.Clamp(open + dt * .8f); return; }
            if (w.Signals.Contains(Data.needs)) { opening = true; return; }
            if (MathX.Abs(w.Hero.X - X - 13) > 46 || w.Hero.Y < Y || w.Hero.Y > Y + Height + 8) return;
            if (w.Items.TryGetValue(Data.needs, out var picture)) { opening = true; w.G.Bag.Remove(picture); w.G.Play("gate"); w.G.Shake = .5f; w.G.Say("The key turns. Stone slides away."); } else w.G.Say(Data.text);
        }
        public override bool Blocks(float x, float y) => x > X && x < X + 26 && y > Y && y < Y + Height * (1 - open);
        public override void Draw(Frame f, PlatformStage w, float x, float y) { var s = w.G.Content.Sheet("items"); int up = MathX.Round(open * Height); f.Sprite(s, s.Frame("door"), x, y - up, false, 1, false, up); }
    }

    /// <summary>A stone sea-beast mouth that spits fire to the left, or to the right if a is 1.</summary>
    [Named("firemouth")] public sealed class FireMouth : Entity
    {
        float wait;
        public override void Spawn(PlatformStage w) { X = Data.x * Tile.Size + 16; Y = Data.y * Tile.Size + 16; Dir = Data.a > 0 ? 1 : -1; wait = 1.2f + MathX.Mod(MathX.Round(Data.x * 7), 10) * .15f; }
        public override void Step(PlatformStage w, float dt) { wait -= dt; if (wait > 0) return; wait = 2.7f; if (HeroNear(w, 420, 150)) { w.Bolts.Add(new Shot { X = X + Dir * 6, Y = Y + 6, Vx = Dir * 150, Clip = "fire", Damage = w.Level.hazardDamage }); w.G.Play("dart"); } }
        public override void Draw(Frame f, PlatformStage w, float x, float y) => f.Sprite("items", wait < .45f || wait > 2.5f ? "makara_open" : "makara_shut", x, y, Dir > 0);
    }

    /// <summary>A burning wall torch. It lights everything near it.</summary>
    [Named("torch")] public sealed class Torch : Entity
    {
        public override bool Behind => true;
        public override void Spawn(PlatformStage w) { X = Data.x * Tile.Size; Y = Data.y * Tile.Size; }
        public override void Draw(Frame f, PlatformStage w, float x, float y)
        {
            var s = w.Skin; f.Sprite(s, s.Frame("torch"), x, y); float k = .9f + MathX.Sin(Age * 13 + X) * .08f + MathX.Sin(Age * 29 + X) * .06f;
            f.Glow(x + 16, y - 4, 62, 0xff7a28, .3f * k); f.Clip("fx", "flame", Age + X, x + 16, y + 2); for (int i = 0; i < 4; i++) { float a = (Age * .7f + i * .25f + X * .13f) % 1; f.Glow(x + 16 + MathX.Sin(a * 7 + i * 2 + X) * 5 * (.4f + a), y - 8 - a * 34, 2.2f, 0xffa040, 1 - a); }
            f.Light(x + 16, y - 2, 150, 1.5f * k, .84f * k, .4f * k);
        }
    }

    /// <summary>Where Hanuman wakes after resting. Invisible.</summary>
    [Named("checkpoint")] public sealed class Checkpoint : Entity { public override void Step(PlatformStage w, float dt) { if (HeroNear(w, 40, 6)) w.Checkpoint = Data; } }
    /// <summary>Ends the level when Hanuman stands here. With "needs" it waits for that signal and says "text" until then.</summary>
    [Named("exit")] public sealed class Exit : Entity
    {
        public override void Step(PlatformStage w, float dt) { if (!HeroNear(w, 24, 40) || !w.Hero.Grounded) return; if (string.IsNullOrEmpty(Data.needs) || w.Signals.Contains(Data.needs)) w.Finish(); else w.G.Say(Data.text); }
    }
    /// <summary>Shows "text" when Hanuman comes near.</summary>
    [Named("sign")] public sealed class Sign : Entity { public override void Step(PlatformStage w, float dt) { if (HeroNear(w, 40, 40)) { w.G.Say(Data.text); Gone = true; } } }
    /// <summary>A picture from the tileset, built into the back wall: columns, windows and so on. x, y is its top left cell.</summary>
    [Named("decor")] public sealed class Decor : Entity { public override void Spawn(PlatformStage w) => Gone = true; }
    /// <summary>A person who speaks in the level's intro and then walks off. "sprite" is a sheet with a "walk" clip.</summary>
    [Named("person")] public sealed class Person : Entity
    {
        public override bool Behind => true;
        public override void Step(PlatformStage w, float dt) { X += 46 * dt; if (X > w.CamX + Frame.Width + 60) Gone = true; Moving = true; }
        public bool Moving;
        public override void Draw(Frame f, PlatformStage w, float x, float y) => f.Clip(Data.sprite, "walk", Moving ? Age : 0, x, y, !Moving && w.Hero.X < X);
    }

    /// <summary>Something that belongs with others of the same "id". When the last of them is done, the signal with that id is given and "after" is said.</summary>
    public abstract class OneOfMany : Entity
    {
        bool done; public override bool On { get => done; set => done = value; }
        protected void Finish(PlatformStage w)
        {
            done = true; if (string.IsNullOrEmpty(Data.id)) return; int left = 0; foreach (var e in w.Entities) if (e is OneOfMany o && !o.done && o.Data.id == Data.id && o.Counts) left++;
            if (left == 0) { w.Signals.Add(Data.id); w.G.Say(string.IsNullOrEmpty(Data.after) ? Data.text : Data.after); w.G.Play("gate"); } else w.G.Say(Data.text);
        }
        /// <summary>Whether the others wait for this one.</summary>
        public virtual bool Counts => true;
    }

    /// <summary>A thing that a stone or a passing child knocks over. "sprite" is its picture as sheet/name; with "_broken" added it is the picture left behind.</summary>
    [Named("breakable")] public sealed class Breakable : OneOfMany
    {
        public override void Step(PlatformStage w, float dt) { if (!On && MathX.Abs(w.Hero.X - X) < 20 && MathX.Abs(w.Hero.Y - Y) < 26 && (MathX.Abs(w.Hero.Vx) > 60 || !w.Hero.Grounded)) Break(w); }
        public override bool Struck(PlatformStage w, Shot s) { if (On || MathX.Abs(s.X - X) > 20 || s.Y < Y - 44 || s.Y > Y) return false; Break(w); return true; }
        void Break(PlatformStage w) { w.G.Gems++; w.G.Play("chip"); w.G.Play("thud"); w.G.Shake = .15f; w.G.Burst(X, Y - 14, 18, GameContext.Dust, 170); Finish(w); }
        public override void Draw(Frame f, PlatformStage w, float x, float y) { var p = w.G.Content.Picture(On ? Data.sprite + "_broken" : Data.sprite); if (!On) f.Shadow(x, y, 30); if (p != null) f.Sprite(p.Home(null), p, x, y); }
    }

    /// <summary>A house in Lanka that Hanuman sets alight with his burning tail as he passes. With a = 1 it is spared.</summary>
    [Named("house")] public sealed class House : OneOfMany
    {
        float fire; public override bool Behind => true; public override bool Counts => Data.a != 1;
        public override void Step(PlatformStage w, float dt)
        {
            if (On) { fire = MathX.Clamp(fire + dt * .5f); return; } if (!HeroNear(w, 46, 150)) return; if (!Counts) { On = true; w.G.Say(Data.text); return; }
            w.G.Play("dart"); w.G.Burst(X, Y - 60, 24, GameContext.Fire, 170, -60); Finish(w);
        }
        public override void Draw(Frame f, PlatformStage w, float x, float y)
        {
            var p = w.G.Content.Picture(Data.sprite); if (p != null) f.Sprite(p.Home(null), p, x, y); if (!On || !Counts) return; f.Dye(new Vec3(1 - fire * .35f, 1 - fire * .5f, 1 - fire * .6f)); f.Glow(x, y - 60, 120 * fire, 0xff6a18, .55f); f.Light(x, y - 60, 230, 1.7f * fire, .8f * fire, .3f * fire);
            for (int i = 0; i < 9; i++) { float fx = x - 64 + i * 16, fy = y - 18 - MathX.Mod(i * 37, 74); f.Clip("fx", "flame", Age + i * .31f, fx, fy + 8); f.Scale(.6f + fire * 1.3f, fx, fy + 8); }
        }
    }

    /// <summary>Someone who stays: "sprite" is a picture as sheet/name. Says "text" when Hanuman comes near. a = 1 looks left.</summary>
    [Named("friend")] public sealed class Friend : Entity
    {
        bool said; public override bool Behind => true;
        public override void Step(PlatformStage w, float dt) { if (!said && HeroNear(w, 70, 70)) { said = true; w.G.Say(Data.text); if (Data.b > 0) { w.G.Heal((int)Data.b); w.G.Play("fruit"); } } }
        public override void Draw(Frame f, PlatformStage w, float x, float y) { var p = w.G.Content.Picture(Data.sprite); if (p == null) return; f.Shadow(x, y, 44); f.Sprite(p.Home(null), p, x, y, Data.a == 1); f.Light(x, y - 40, 110, .5f, .42f, .3f); }
    }

    /// <summary>A light without a torch, for dark places. a is how far it reaches, sprite an optional picture.</summary>
    [Named("lamp")] public sealed class Lamp : Entity
    {
        public override void Draw(Frame f, PlatformStage w, float x, float y) { float r = Data.a > 0 ? Data.a : 120, k = .85f + MathX.Sin(Age * 2 + X) * .15f; f.Glow(x, y - 16, r * .3f, 0xffc060, .5f * k); f.Light(x, y - 16, r, 1.3f * k, .95f * k, .45f * k); var p = w.G.Content.Picture(Data.sprite); if (p != null) f.Sprite(p.Home(null), p, x, y); }
    }
}
