using System.Collections.Generic;
using System.Linq;
using Math = System.Math;

namespace Hanuman.Core
{
    /// <summary>A walk-and-climb level. It owns the map, Hanuman and everything placed in the level file.</summary>
    [Named("platform")]
    public class PlatformStage : Stage
    {
        public new GameContext G => base.G;
        public TileMap Map { get; private set; } public Hero Hero { get; private set; } public LevelData Level { get; private set; } public SheetData Skin { get; private set; }
        public readonly List<Entity> Entities = new List<Entity>(); public readonly List<Shot> Shots = new List<Shot>(), Bolts = new List<Shot>();
        /// <summary>Levers pulled so far, by id, and items carried, by id with their picture.</summary>
        public readonly HashSet<string> Signals = new HashSet<string>(); public readonly Dictionary<string, string> Items = new Dictionary<string, string>();
        public EntityData Checkpoint; public string LeverHint; public float CamX, CamY;
        protected override List<string> EffectNames => Data.effects.Count > 0 ? Data.effects : Level.effects; public override float ViewX => CamX; public override float ViewY => CamY;
        /// <summary>The wave being fought, or -1 before the first.</summary>
        public int Wave { get; private set; } = -1; bool WavesOver => Level.waves.Count == 0 || Signals.Contains("waves"); float waveWait; readonly List<Foe> wave = new List<Foe>();
        public override float Meter(out int dark, out int light) { dark = 0x7a1420; light = 0xff5a40; foreach (var e in Entities) if (e is Foe b && b.Stats.boss && !b.Defeated && !b.Beaten && MathX.Abs(b.X - Hero.X) < 420 && MathX.Abs(b.Y - Hero.Y) < 260) return b.Health; return -1; }
        TileSkin skin; float inside, introTime; int line;

        protected override void Enter()
        {
            Level = G.Content.Level(Data.level); Map = new TileMap(Level); Skin = G.Content.Sheet(Level.tileset); skin = new TileSkin(Map, Skin, Level.entities.Where(e => e.type == "decor"), G.Content.Picture);
            beaten.Clear(); Signals.Clear(); Items.Clear(); G.Bag.Clear(); Entities.Clear(); skin.Tint = Level.tint != null && Level.tint.Length > 2 ? Rgb(Level.tint) : Vec3.One; Checkpoint = null; LeverHint = null; leg = 0; Wave = -1; waveWait = 0; wave.Clear(); foreach (var d in Level.entities) Add(d); line = 0; introTime = 0; Place(Level.spawnX, Level.spawnY); if (Level.intro.Count > 0) G.Say(Level.intro[0]);
        }
        /// <summary>Puts a new thing in the level while it runs.</summary>
        public Entity Add(EntityData d)
        {
            Entity e = G.Content.Foes.TryGetValue(d.type ?? "", out var foe) ? new Foe(foe, G.Content) : Registry.Entities.Make(d.type); e.Data = d; e.Spawn(this); if (!e.Gone) Entities.Add(e); return e;
        }
        void Place(float x, float y) => Stand(x * Tile.Size + 16, (y + 1) * Tile.Size);
        void Stand(float x, float y) { Hero = new Hero(G.Hero, G.Content.Sheet(G.Hero.sheet), x, y); Shots.Clear(); Bolts.Clear(); Follow(1000); inside = Map.Back(TileMap.Cell(Hero.X), TileMap.Cell(Hero.Y - 30)) != Tile.Empty ? 1 : 0; }
        // Doors opened and things collected stay so; creatures come back, except right beside him.
        public override void Retry()
        {
            Place(Checkpoint?.x ?? Level.spawnX, Checkpoint?.y ?? Level.spawnY); Wake();
        }
        void Wake()
        {
            Entities.RemoveAll(e => e is Foe); wave.Clear(); if (Wave >= 0 && !WavesOver) { Wave--; waveWait = 1.6f; } var over = beaten;
            foreach (var d in Level.entities) if (G.Content.Foes.ContainsKey(d.type ?? "") && !(d.id != null && over.Contains(d.id))) { var e = Add(d); if (MathX.Abs(e.X - Hero.X) < 130 && MathX.Abs(e.Y - Hero.Y) < 100) Entities.Remove(e); }
        }

        // A save names things by kind and cell, so it still fits after other things were added to the level.
        static string Key(EntityData d) => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}@{1},{2}", d.type, d.x, d.y);
        public override void Remember(StageSave s)
        {
            if (Talking) return; s.used = true; s.x = Hero.FirmX; s.y = Hero.FirmY; s.dir = Hero.Dir; s.checkpoint = Checkpoint != null ? Key(Checkpoint) : ""; s.leverHint = LeverHint ?? "";
            var here = new HashSet<string>(Entities.Select(e => Key(e.Data))); s.gone.AddRange(Level.entities.Where(d => d.type != "decor" && !G.Content.Foes.ContainsKey(d.type ?? "")).Select(Key).Where(k => !here.Contains(k)));
            s.on.AddRange(Entities.Where(e => e.On).Select(e => Key(e.Data))); s.signals.AddRange(Signals); s.progress = WavesOver ? 0 : Wave + 1; s.bag.AddRange(G.Bag); foreach (var i in Items) s.items.Add(new ItemSave { id = i.Key, picture = i.Value });
        }
        public override void Restore(StageSave s)
        {
            line = Level.intro.Count; Entities.RemoveAll(e => s.gone.Contains(Key(e.Data))); foreach (var e in Entities) if (s.on.Contains(Key(e.Data))) e.On = true;
            Signals.UnionWith(s.signals); beaten.UnionWith(s.signals); Wave = MathX.Clamp((int)s.progress - 1, -1, Level.waves.Count - 1); foreach (var i in s.items) Items[i.id] = i.picture; G.Bag.AddRange(s.bag); Checkpoint = Level.entities.Find(d => Key(d) == s.checkpoint); LeverHint = s.leverHint.Length > 0 ? s.leverHint : null;
            // If the level was rebuilt since and he would stand in stone or in the air, the checkpoint will do.
            if (Map.SolidPixel(s.x, s.y + 2) && !Map.SolidPixel(s.x, s.y - 4) && !Map.SolidPixel(s.x, s.y - 40) && !Map.SolidPixel(s.x, s.y - G.Hero.tall + 4)) Stand(s.x, s.y); else Place(Checkpoint?.x ?? Level.spawnX, Checkpoint?.y ?? Level.spawnY); Hero.Dir = s.dir < 0 ? -1 : 1; Follow(1000); Wake(); G.Say(Level.title);
        }
        readonly HashSet<string> beaten = new HashSet<string>();
        /// <summary>Called when an enemy is beaten. One with an id gives a signal and does not come back.</summary>
        public void Beaten(Foe e) { if (!string.IsNullOrEmpty(e.Data?.id)) { Signals.Add(e.Data.id); beaten.Add(e.Data.id); } G.Say(e.Data?.after); if (e.Stats.boss) { G.Shake = .6f; G.Flash = .4f; G.Play("roar"); } }
        void StepWaves(float dt)
        {
            if (WavesOver || Hero.X < Level.waveFrom * Tile.Size && Wave < 0) return; if (Wave >= 0 && wave.Any(e => !e.Gone && !e.Defeated && !e.Beaten)) return;
            if (Wave >= 0 && wave.Count > 0) { wave.Clear(); waveWait = 1.8f; if (Wave + 1 >= Level.waves.Count) { Signals.Add("waves"); G.Heal(2); G.Play("gate"); return; } G.Heal(1); }
            waveWait -= dt; if (waveWait > 0) return; Wave++; var next = Level.waves[Wave]; if (!string.IsNullOrEmpty(next.music)) G.Music = next.music; G.Say(next.text); foreach (var d in next.foes) if (Add(d) is Foe f) { wave.Add(f); G.Burst(f.X, f.CenterY, 14, GameContext.Dust, 120); }
        }
        public void Finish() => Done = true;
        public bool Blocked(float x, float y) { foreach (var e in Entities) if (e.Blocks(x, y)) return true; return false; }
        public bool Talking => line < Level.intro.Count;

        public override void Step(Intent input, float dt)
        {
            if (Talking) { introTime += dt; foreach (var e in Entities) e.Age += dt; if (input.Any && introTime > .3f) { introTime = 0; line++; if (Talking) G.Say(Level.intro[line]); else G.Say(G.Touch ? "Stick to run and climb. JUMP. HIT throws stones." : G.Hero.shrinks ? "SPACE jumps, X throws. Hold DOWN to be as small as a cat." : "Arrows run and climb. SPACE jumps. X throws stones."); } return; }
            G.PlayTime += dt; Hero.Step(this, input, dt);
            for (int i = 0; i < Entities.Count; i++) { var e = Entities[i]; e.Age += dt; e.Step(this, dt); }
            foreach (var s in Shots) { Fly(s, dt, GameContext.Stone, "chip"); if (!s.Gone) foreach (var b in Bolts) if (!b.Gone && MathX.Len(b.X - s.X, b.Y - s.Y) < 14) { b.Gone = s.Gone = true; G.Burst(b.X, b.Y, 10, GameContext.Fire, 110, 0); } if (!s.Gone) foreach (var e in Entities) if (e.Struck(this, s)) { s.Gone = true; break; } }
            foreach (var b in Bolts) { Fly(b, dt, GameContext.Fire, null); if (!b.Gone && MathX.Abs(b.X - Hero.X) < G.Hero.halfWidth + 4 && b.Y > Hero.Top && b.Y < Hero.Y) { if (Hero.Safe <= 0) b.Gone = true; Hero.Hurt(this, MathX.Sign(b.Vx), b.Damage); } }
            StepWaves(dt); Along(); Entities.RemoveAll(e => e.Gone); Shots.RemoveAll(s => s.Gone); Bolts.RemoveAll(s => s.Gone); Follow(dt);
        }
        void Fly(Shot s, float dt, int[] sparks, string sound)
        {
            s.X += s.Vx * dt; s.Y += s.Vy * dt; s.Vy += s.Gravity * dt; s.Spin += dt; if (MathX.Abs(s.X - Hero.X) > 600) s.Gone = true;
            else if (Map.SolidPixel(s.X, s.Y) || Blocked(s.X, s.Y)) { s.Gone = true; G.Burst(s.X, s.Y, 6, sparks, 80); if (sound != null) G.Play(sound); }
        }
        void Follow(float dt)
        {
            float x = MathX.Clamp(Hero.X - 320 + Hero.Dir * 40, 0, Map.W * Tile.Size - Frame.Width), y = MathX.Clamp(Hero.Y - 190, 0, Map.H * Tile.Size - G.PlayHeight);
            CamX = MathX.Follow(CamX, x, 4, dt); CamY = MathX.Follow(CamY, y, 4.5f, dt);
        }

        // ---- Vayu's help ----
        int leg;
        public override string Whereabouts
        {
            get
            {
                if (Talking || GetType() != typeof(PlatformStage)) return null; int done = 0, boss = 0; foreach (var e in Entities) { if (e is OneOfMany o && o.On) done++; if (e is Foe b && b.Stats.boss) boss = (int)(b.Health * 10); }
                return $"{TileMap.Cell(Hero.X) / 5} {TileMap.Cell(Hero.Y) / 4} {Signals.Count} {Items.Count} {Wave} {done} {boss}";
            }
        }
        public override float HelpX => Hero.X - MathX.Round(CamX); public override float HelpY => Hero.Middle - MathX.Round(CamY);
        bool ExitFree => Level.entities.TrueForAll(e => e.type != "exit" || string.IsNullOrEmpty(e.needs) || Signals.Contains(e.needs));
        float PlaceX(int i) => (i < 0 ? Level.spawnX * Tile.Size + 16 : Level.way[i].x * Tile.Size); float PlaceY(int i) => (i < 0 ? Level.spawnY + 1 : Level.way[i].row) * Tile.Size;
        bool At(int i, float dx) => MathX.Abs(Hero.X - PlaceX(i)) < dx && MathX.Abs(Hero.Y - PlaceY(i)) < 12;
        void Along() { for (int i = leg; i < Level.way.Count && i < leg + 7; i++) if (At(i, 26)) leg = i + 1; }
        /// <summary>The next place on the way from where he stands. Where the way passes the same spot twice, a lever or a key says which pass it is: what he has yet to fetch comes first, and what lies before the last one fetched is done.</summary>
        public int NextPlace()
        {
            var way = Level.way; int from = 0, to = way.Count - 1; for (int i = 0; i < way.Count; i++) foreach (var e in Level.entities) if ((e.type == "key" || e.type == "lever") && MathX.Abs(e.x + .5f - way[i].x) < 1.6f && e.y < way[i].row && e.y > way[i].row - 3) { if (Signals.Contains(e.id) || Items.ContainsKey(e.id)) from = Math.Max(from, i + 1); else to = Math.Min(to, i); }
            from = Math.Max(from, leg); int best = 0; float least = 1e9f; for (int i = 0; i <= to; i++)
            {
                // Height counts for more than width: the floor above is farther than the end of this one.
                float ax = PlaceX(i - 1), ay = PlaceY(i - 1), vx = PlaceX(i) - ax, vy = (PlaceY(i) - ay) * 6, px = Hero.X - ax, py = (Hero.Y - ay) * 6, k = MathX.Clamp((px * vx + py * vy) / Math.Max(1, vx * vx + vy * vy));
                float far = MathX.Len(px - vx * k, py - vy * k) + (i < from ? 60 + from - i : i - from); if (far < least) { least = far; best = i; }
            }
            while (best < to && (way[best].how == "fight" ? ExitFree : At(best, 14))) best++; return best;
        }
        public override string Help(bool exact, out float dx, out float dy)
        {
            var way = Level.way; var say = G.Content.Help; dx = dy = 0; if (way.Count == 0) return base.Help(exact, out dx, out dy); int n = NextPlace();
            // At the end with the exit shut: back to whatever is still to be done.
            if (n >= way.Count - 1 && !ExitFree)
            {
                OneOfMany left = null; foreach (var e in Entities) if (e is OneOfMany o && !o.On && o.Counts && (left == null || MathX.Abs(o.X - Hero.X) < MathX.Abs(left.X - Hero.X))) left = o;
                if (left != null) { dx = left.X - Hero.X; dy = left.Y - Hero.Y; return Sentence((dx < 0 ? say.left : say.right) + ", " + say.one); } int fight = way.FindIndex(p => p.how == "fight"); if (fight >= 0) n = fight;
            }
            dx = PlaceX(n) - Hero.X; dy = PlaceY(n) - Hero.Y; if (!exact) for (int i = n; i < way.Count && i < n + 6; i++) if (!string.IsNullOrEmpty(way[i].hint)) return way[i].hint;
            var words = new List<string>(); string last = ""; float x = Hero.X, y = Hero.Y; for (int i = n; i < way.Count && words.Count < 3; i++)
            {
                float tx = PlaceX(i), ty = PlaceY(i); bool left = tx < x; string how = way[i].how ?? ""; if (how == "fight" && ExitFree) continue; string side = left ? say.left : say.right, to = how == "up" ? say.climbUp : how == "down" ? say.climbDown : how == "lever" ? say.lever : how == "crawl" ? say.crawl : how == "fight" ? say.fight : MathX.Abs(tx - x) < 20 ? "" : y - ty > 80 ? left ? say.upLeft : say.upRight : side;
                if ((how == "up" || how == "down" || how == "lever") && MathX.Abs(tx - x) > 40 && last != side) { words.Add(last = side); if (words.Count == 3) break; }
                if (to != "" && to != last) words.Add(last = to); x = tx; y = ty; if (how == "fight") break;
            }
            string t = ""; foreach (var w in words) { string longer = t + (t == "" ? "" : say.then) + w; if (Frame.TextWidth(say.name + ": " + longer) > 500) break; t = longer; } return Sentence(t != "" ? t : dx < 0 ? say.left : say.right);
        }
        static string Sentence(string t) => t.Length == 0 ? t : char.ToUpperInvariant(t[0]) + t.Substring(1) + ".";

        public override void Draw(Frame f)
        {
            int cx = MathX.Round(CamX), cy = MathX.Round(CamY); float along = cx / System.Math.Max(1f, Map.W * Tile.Size - Frame.Width); var b = Level.backdrop;
            inside += ((Map.Back(TileMap.Cell(Hero.X), TileMap.Cell(Hero.Y - 30)) != Tile.Empty ? 1 : 0) - inside) * .06f;
            var day = Level.light; f.Ambient = Vec3.Lerp(Rgb(day.ambient), Rgb(day.ambientInside), inside); f.Key = Vec3.Lerp(Rgb(day.key), Rgb(day.keyInside), inside); f.KeyDir = new Vec3(.75f, -.3f, .55f);
            f.Sky(b.sky); if (b.sun) f.Sun(MathX.Lerp(b.sunX0, b.sunX1, along), MathX.Lerp(b.sunY0, b.sunY1, MathX.Ease(along)), MathX.Lerp(b.sunR0, b.sunR1, along));
            foreach (var p in b.layers) f.Layer(p.image, cx * p.depth + G.Time * p.drift, p.y - cy * p.depth, p.dark);
            skin.DrawBack(f, cx, cy); foreach (var e in Entities) if (e.Behind && Visible(e, cx, cy)) e.Draw(f, this, e.X - cx, e.Y - cy);
            EffectsBehind(f); skin.DrawFront(f, cx, cy); foreach (var e in Entities) if (!e.Behind && Visible(e, cx, cy)) e.Draw(f, this, e.X - cx, e.Y - cy);
            DrawHero(f, cx, cy); var stone = G.Content.Sheet("items");
            foreach (var s in Shots) if (s.Clip == "arrow") f.Arrow(s.X - cx, s.Y - cy, s.Vx, s.Vy); else f.Sprite(stone, stone.At(s.Clip, s.Spin), s.X - cx, s.Y - cy);
            foreach (var s in Bolts) if (s.Clip == "arrow") f.Arrow(s.X - cx, s.Y - cy, s.Vx, s.Vy, 0xff9a50); else { f.Glow(s.X - cx, s.Y - cy, 30, 0xff6a18, .55f); f.Clip("fx", s.Clip, s.Spin, s.X - cx, s.Y - cy, s.Vx > 0); f.Light(s.X - cx, s.Y - cy, 90, 1.5f, .7f, .25f); }
            G.DrawSparks(f, cx, cy); if (Talking && introTime > 1 && G.Time % 1 < .7f) f.Text(G.Touch ? "TAP" : "SPACE", 628, 298, 0xffffff, 1);
        }
        static Vec3 Rgb(float[] c) => new Vec3(c[0], c[1], c[2]);
        protected virtual void DrawHero(Frame f, int cx, int cy) { Hero.Draw(f, Hero.X - cx, Hero.Y - cy, G.Time, G.Content.Picture(G.Hero.rider)); if (Level.heroLight > 0) f.Light(Hero.X - cx, Hero.Middle - cy, Level.heroLight, .95f, .8f, .6f, 40); }
        static bool Visible(Entity e, int cx, int cy) => e.X > cx - 130 && e.X < cx + Frame.Width + 130 && e.Y > cy - 160 && e.Y < cy + Frame.Height + 130;
    }
}
