namespace Hanuman.Core
{
    /// <summary>A creature. What it is like comes from a file in Foes; what it does comes from its behaviour class.</summary>
    public sealed class Foe : Entity
    {
        /// <summary>How much of its strength is left, from 0 to 1.</summary>
        public float Health => MathX.Clamp(hp / (float)System.Math.Max(1, Stats.hp)); public bool Beaten { get; private set; }
        /// <summary>Speed up or down, for those that leap. floor is where it stands.</summary>
        public float Vy; public bool InAir => Y < HomeY - .5f; bool met;
        public readonly FoeData Stats; readonly FoeBehaviour mind; readonly SheetData sheet;
        public string Clip; public float Wait, HomeX, HomeY, Left, Right, AnimRate = 1; public int Loot; public bool Alert;
        int hp; float flash, fall, vx, vy; bool falling;
        public float CenterY => Y + Stats.centerY;
        public bool Defeated => falling;

        public Foe(FoeData stats, ContentDb db) { Stats = stats; hp = stats.hp; sheet = db.Sheet(stats.sheet); mind = Registry.Behaviours.Make(stats.behaviour); Clip = stats.walkClip; Dir = -1; }
        public override void Spawn(PlatformStage w) { base.Spawn(w); mind.Place(this); HomeX = X; HomeY = Y; bool range = Data.b > Data.a; Left = range ? Data.a * Tile.Size + 24 : X - 64; Right = range ? Data.b * Tile.Size + 8 : X + 64; }
        public override void Step(PlatformStage w, float dt)
        {
            flash -= dt; Wait -= dt; if (Beaten) return;
            if (!met && MathX.Abs(w.Hero.X - X) < 300 && MathX.Abs(w.Hero.Y - Y) < 180) { met = true; w.G.Say(Data.text); }
            if (falling) { fall -= dt; vy += 700 * dt; X += vx * dt; Y += vy * dt; Gone = fall <= 0; return; }
            mind.Step(this, w, dt); if (Gone) return; float dx = w.Hero.X - X, dy = w.Hero.Middle - CenterY; if (Stats.overlooks && w.Hero.Small) return;
            if (MathX.Abs(dx) < Stats.touchW && MathX.Abs(dy) < Stats.touchH && w.Hero.Safe <= 0 && !mind.Touch(this, w)) w.Hero.Hurt(w, MathX.Sign(dx) == 0 ? 1 : MathX.Sign(dx), Stats.damage);
        }
        public override bool Struck(PlatformStage w, Shot s)
        {
            if (falling || Beaten || MathX.Abs(s.X - X) > Stats.hitW || MathX.Abs(s.Y - CenterY) > Stats.hitH) return false;
            flash = .1f; w.G.Play("thud"); w.G.Burst(s.X, s.Y, 10, GameContext.Fire, 120, 200);
            hp -= s.Damage; if (hp > 0) { mind.Hit(this, w); return true; }
            if (Loot > 0) { w.G.Gems += Loot; w.G.Say("You got your treasure back!"); } w.G.Gems += Stats.treasure; w.Beaten(this); if (!string.IsNullOrEmpty(Stats.downClip)) { Beaten = true; Alert = false; Clip = Stats.downClip; Y = HomeY; return true; } falling = true; fall = 1.4f; vx = MathX.Sign(s.Vx) * 90; vy = -200; return true;
        }
        public override void Draw(Frame f, PlatformStage w, float x, float y)
        {
            if (flash > 0) f.Light(x, y + Stats.centerY, 60, 3, 3, 3);
            if (w.Map.SolidPixel(X, Y + 2)) f.Shadow(x, y, Stats.hitW * 1.7f); var c = Stats.tint; f.Sprite(sheet, sheet.At(Clip, Age * AnimRate), x, y, Dir < 0); f.Scale(Stats.size, x, y); if (c != null && c.Length > 2 && (c[0] != 1 || c[1] != 1 || c[2] != 1)) f.Dye(new Vec3(c[0], c[1], c[2])); if (Loot > 0 && !falling) f.Sprite("items", "ruby", x + Dir * 4, y + 15);
            if (Alert) f.Text("!", x, y + Stats.centerY * 2 - 30, 0xffd040, .5f, 32);
        }
    }

    /// <summary>How a creature acts. Subclass it, name it with [Named("...")] and use the name as "behaviour" in a foe file.</summary>
    public abstract class FoeBehaviour
    {
        /// <summary>Called once, before home is remembered. Flyers move to the middle of their cell.</summary>
        public virtual void Place(Foe e) { }
        public abstract void Step(Foe e, PlatformStage w, float dt);
        /// <summary>Touching Hanuman. Return true if something other than harm happened.</summary>
        public virtual bool Touch(Foe e, PlatformStage w) => false;
        /// <summary>Struck by a stone but not beaten.</summary>
        public virtual void Hit(Foe e, PlatformStage w) { }
        protected static void Patrol(Foe e, float dt) { e.X += e.Dir * e.Stats.walkSpeed * dt; if (e.X < e.Left) e.Dir = 1; if (e.X > e.Right) e.Dir = -1; e.Clip = e.Stats.walkClip; }
        /// <summary>Lets arrows go at Hanuman: one, or a fan of them.</summary>
        protected static void Shoot(Foe e, PlatformStage w, int n)
        {
            float x = e.X + e.Dir * 20 * e.Stats.size, y = e.CenterY - 6, a = (float)System.Math.Atan2(w.Hero.Middle - y, w.Hero.X - x), v = e.Stats.projectileSpeed;
            for (int i = 0; i < n; i++) { float b = a + (i - (n - 1) / 2f) * e.Stats.fan; w.Bolts.Add(new Shot { X = x, Y = y, Vx = MathX.Cos(b) * v, Vy = MathX.Sin(b) * v, Clip = e.Stats.projectile, Damage = e.Stats.damage }); } w.G.Play("dart");
        }
        protected static bool Sees(Foe e, PlatformStage w) { if (e.Stats.overlooks && w.Hero.Small) return false; float dx = w.Hero.X - e.X; return MathX.Abs(dx) < e.Stats.sight && MathX.Abs(w.Hero.Y - e.Y) < 50 && dx * e.Dir > 0; }
        /// <summary>Flies towards a point. Returns true on arrival.</summary>
        protected static bool FlyTo(Foe e, float x, float y, float speed, float dt) { float dx = x - e.X, dy = y - e.CenterY, l = MathX.Len(dx, dy); if (l < 3) return true; e.X += dx / l * speed * dt; e.Y += dy / l * speed * dt; if (MathX.Abs(dx) > 4) e.Dir = MathX.Sign(dx); return false; }
    }

    /// <summary>Walks to and fro and hurts on touch.</summary>
    [Named("patroller")] public sealed class Patroller : FoeBehaviour { public override void Step(Foe e, PlatformStage w, float dt) => Patrol(e, dt); }

    /// <summary>Walks to and fro, snorts when it sees Hanuman, then charges.</summary>
    [Named("charger")] public sealed class Charger : FoeBehaviour
    {
        enum Mode { Walk, Warn, Charge } Mode mode;
        public override void Step(Foe e, PlatformStage w, float dt)
        {
            e.Alert = mode == Mode.Warn; e.AnimRate = mode == Mode.Warn ? 3 : 1;
            if (mode == Mode.Walk) { Patrol(e, dt); if (Sees(e, w)) { mode = Mode.Warn; e.Wait = e.Stats.warnTime; w.G.Play(e.Stats.warnSound); } }
            else if (mode == Mode.Warn) { if (e.Wait <= 0) Run(e, e.Stats.attackTime); }
            else { e.X += e.Dir * e.Stats.attackSpeed * dt; if (e.X < e.Left || e.X > e.Right || e.Wait <= 0) { e.X = MathX.Clamp(e.X, e.Left, e.Right); mode = Mode.Walk; e.Dir = -e.Dir; } }
        }
        void Run(Foe e, float time) { mode = Mode.Charge; e.Wait = time; e.Clip = e.Stats.attackClip; e.Alert = false; }
        public override void Hit(Foe e, PlatformStage w) { e.Dir = w.Hero.X < e.X ? -1 : 1; Run(e, e.Stats.attackTime - .2f); }
    }

    /// <summary>Slides to and fro slowly. When Hanuman comes close it rises, waits, then darts forward and draws back.</summary>
    [Named("striker")] public sealed class Striker : FoeBehaviour
    {
        enum Mode { Slide, Warn, Dart, Back } Mode mode; float from;
        public override void Step(Foe e, PlatformStage w, float dt)
        {
            float dx = w.Hero.X - e.X; bool near = MathX.Abs(dx) < e.Stats.sight && MathX.Abs(w.Hero.Y - e.Y) < 50; e.Alert = mode == Mode.Warn;
            switch (mode)
            {
                case Mode.Slide: Patrol(e, dt); if (near && e.Wait <= 0) { mode = Mode.Warn; e.Wait = e.Stats.warnTime; e.Dir = dx < 0 ? -1 : 1; w.G.Play(e.Stats.warnSound); } break;
                case Mode.Warn: if (e.Wait <= 0) { mode = Mode.Dart; e.Wait = e.Stats.attackTime; e.Clip = e.Stats.attackClip; e.Age = 0; from = e.X; } break;
                case Mode.Dart: e.X += e.Dir * e.Stats.attackSpeed * dt; if (e.Wait <= 0) mode = Mode.Back; break;
                default: e.X -= e.Dir * e.Stats.attackSpeed * .4f * dt; if ((e.X - from) * e.Dir <= 0) { e.X = from; mode = Mode.Slide; e.Wait = e.Stats.restTime; } break;
            }
        }
    }

    /// <summary>Hovers, dives at Hanuman and flies home. With "steals" it takes treasure instead of hurting him.</summary>
    [Named("swooper")] public sealed class Swooper : FoeBehaviour
    {
        enum Mode { Hover, Dive, Home, Flee } Mode mode;
        public override void Place(Foe e) => e.Y -= 16;
        public override void Step(Foe e, PlatformStage w, float dt)
        {
            switch (mode)
            {
                case Mode.Hover: e.Y = e.HomeY + MathX.Sin(e.Age * 2 + e.HomeX) * 7; if (MathX.Len(w.Hero.X - e.X, w.Hero.Y - 28 - e.CenterY) < e.Stats.sight) { mode = Mode.Dive; e.Wait = e.Stats.attackTime; } break;
                case Mode.Dive: FlyTo(e, w.Hero.X, w.Hero.Y - 28, e.Stats.attackSpeed, dt); if (e.Wait <= 0) { mode = Mode.Home; e.Wait = e.Stats.restTime; } break;
                case Mode.Home: if (FlyTo(e, e.HomeX, e.HomeY + e.Stats.centerY, e.Stats.attackSpeed * .76f, dt) && e.Wait <= 0) mode = Mode.Hover; break;
                default: e.X += e.Dir * e.Stats.attackSpeed * .85f * dt; e.Y -= 34 * dt; if (e.Wait <= 0) e.Gone = true; break;
            }
        }
        public override bool Touch(Foe e, PlatformStage w)
        {
            if (mode == Mode.Flee) return true; if (!e.Stats.steals || w.G.Gems == 0) return false;
            e.Loot = System.Math.Min(w.G.Gems, 5); w.G.Gems -= e.Loot; mode = Mode.Flee; e.Wait = 5; e.Dir = w.Hero.X < e.X ? 1 : -1; w.Hero.Safe = .5f; w.G.Play("hurt"); w.G.Say("Thief! Knock it down to get your treasure back."); return true;
        }
    }

    /// <summary>Walks to and fro and throws things at Hanuman from a distance.</summary>
    [Named("thrower")] public sealed class Thrower : FoeBehaviour
    {
        bool armed;
        public override void Step(Foe e, PlatformStage w, float dt)
        {
            if (armed) { e.Alert = true; if (e.Wait <= 0) { armed = false; e.Alert = false; e.Wait = e.Stats.restTime; w.Bolts.Add(new Shot { X = e.X + e.Dir * 14, Y = e.CenterY, Vx = e.Dir * e.Stats.projectileSpeed, Clip = e.Stats.projectile, Damage = e.Stats.damage }); w.G.Play("dart"); } return; }
            Patrol(e, dt); if (e.Wait <= 0 && Sees(e, w)) { armed = true; e.Wait = e.Stats.warnTime; e.Clip = e.Stats.attackClip; }
        }
    }

    /// <summary>Walks to and fro and shoots straight at Hanuman, on either side.</summary>
    [Named("archer")] public sealed class Archer : FoeBehaviour
    {
        bool drawn;
        public override void Step(Foe e, PlatformStage w, float dt)
        {
            float dx = w.Hero.X - e.X; if (drawn) { e.Alert = true; if (e.Wait > 0) return; drawn = e.Alert = false; e.Wait = e.Stats.restTime; Shoot(e, w, System.Math.Max(1, e.Stats.shots)); return; }
            Patrol(e, dt); if (e.Wait > 0 || e.Stats.overlooks && w.Hero.Small || MathX.Abs(dx) > e.Stats.sight || MathX.Abs(w.Hero.Y - e.Y) > 130) return;
            drawn = true; e.Dir = dx < 0 ? -1 : 1; e.Wait = e.Stats.warnTime; e.Clip = e.Stats.attackClip; e.Age = 0;
        }
    }

    /// <summary>
    /// A great fighter who holds a place, between columns a and b. In turn it rushes at Hanuman, shoots if "shots" is more than 0, and leaps on him if "leaps" is true.
    /// Every attack shows first for "warnTime", and "restTime" after it is the moment to strike. Below half its strength it hurries.
    /// </summary>
    [Named("champion")] public sealed class Champion : FoeBehaviour
    {
        enum Mode { Come, WarnRush, Rush, WarnShot, WarnLeap, Leap, Rest } Mode mode; int turn; float vx;
        public override void Step(Foe e, PlatformStage w, float dt)
        {
            var s = e.Stats; float dx = w.Hero.X - e.X, haste = e.Health < .5f ? .72f : 1; e.Alert = mode == Mode.WarnRush || mode == Mode.WarnShot || mode == Mode.WarnLeap; e.AnimRate = 1;
            void Go(Mode m, float time) { mode = m; e.Wait = time; e.Age = 0; }
            switch (mode)
            {
                case Mode.Come:
                    if (MathX.Abs(dx) > s.sight || MathX.Abs(w.Hero.Y - e.HomeY) > 210) { Patrol(e, dt); break; }
                    e.Dir = dx < 0 ? -1 : 1; e.Clip = s.walkClip; if (MathX.Abs(dx) > 70) e.X += e.Dir * s.walkSpeed * dt; if (e.Wait > 0) break;
                    int kinds = 1 + (s.shots > 0 ? 1 : 0) + (s.leaps ? 1 : 0), k = turn++ % kinds; Go(k == 0 ? Mode.WarnRush : k == 1 && s.shots > 0 ? Mode.WarnShot : Mode.WarnLeap, s.warnTime * haste); w.G.Play(s.warnSound); break;
                case Mode.WarnRush: e.AnimRate = 2; if (e.Wait <= 0) { Go(Mode.Rush, s.attackTime); e.Clip = s.attackClip; } break;
                case Mode.Rush: e.X += e.Dir * s.attackSpeed * dt; if (e.Wait <= 0 || e.X < e.Left || e.X > e.Right) Go(Mode.Rest, s.restTime * haste); break;
                case Mode.WarnShot: e.Clip = s.attackClip; if (e.Wait <= 0) { Shoot(e, w, s.shots); Go(Mode.Rest, s.restTime * haste); } break;
                case Mode.WarnLeap: e.AnimRate = 2; if (e.Wait <= 0) { Go(Mode.Leap, 3); e.Vy = -430; vx = MathX.Clamp(dx / 1.07f, -260, 260); e.Clip = s.attackClip; } break;
                case Mode.Leap: e.Vy += 800 * dt; e.X += vx * dt; e.Y += e.Vy * dt; if (e.Y >= e.HomeY) { e.Y = e.HomeY; w.G.Shake = .45f; w.G.Play("thud"); w.G.Burst(e.X, e.Y, 26, GameContext.Dust, 190); Go(Mode.Rest, s.restTime * haste); } break;
                default: e.Clip = s.walkClip; e.AnimRate = .5f; if (e.Wait <= 0) Go(Mode.Come, .35f); break;
            }
            e.X = MathX.Clamp(e.X, e.Left, e.Right);
        }
    }
}
