using System;
using System.Linq;
using Hanuman.Core;

namespace Hanuman.Tests
{
    /// <summary>A simple player that walks a list of points. It proves a level can be finished and catches changes that break it.</summary>
    public sealed class Robot
    {
        /// <summary>One place to reach: column, the row of the floor under it, and how ("" walk, "up"/"down" ladder, "lever").</summary>
        public struct Stop { public float X, Row; public string How; public Stop(float x, float row, string how = "") { X = x; Row = row; How = how; } }
        public static readonly Stop[] SumeruShrine = {
            new Stop(12, 22), new Stop(28.5f, 22), new Stop(28.5f, 17, "up"), new Stop(39.4f, 17), new Stop(41.5f, 17), new Stop(43.5f, 17), new Stop(46, 17), new Stop(60.5f, 17, "lever"), new Stop(58.5f, 17), new Stop(58.5f, 12, "up"),
            new Stop(46.6f, 12), new Stop(44.9f, 10), new Stop(43, 12), new Stop(35.6f, 12), new Stop(34, 11), new Stop(32, 12), new Stop(23.5f, 12), new Stop(25.5f, 12), new Stop(25.5f, 17, "down"), new Stop(28.5f, 17), new Stop(28.5f, 22, "down"),
            new Stop(35.5f, 22), new Stop(38.5f, 20), new Stop(42.5f, 22), new Stop(47.5f, 21), new Stop(49.5f, 20), new Stop(52, 22), new Stop(56, 22), new Stop(64, 22), new Stop(68.5f, 22), new Stop(68.5f, 18, "up"), new Stop(71.5f, 17), new Stop(73, 15), new Stop(74.5f, 15), new Stop(74.5f, 10, "up"), new Stop(82, 10), new Stop(86, 9), new Stop(98.5f, 8) };
        public static readonly Stop[] KadaliForest = {
            new Stop(10, 32), new Stop(20, 31), new Stop(29.5f, 30), new Stop(33, 30), new Stop(35.5f, 29), new Stop(38.5f, 30), new Stop(40.5f, 30), new Stop(40.5f, 26, "up"), new Stop(44.4f, 26), new Stop(46.6f, 24), new Stop(49.4f, 24), new Stop(51.6f, 23), new Stop(55, 24), new Stop(58.8f, 30), new Stop(59.6f, 30), new Stop(66, 30), new Stop(75.3f, 30),
            new Stop(79, 29), new Stop(82, 28), new Stop(85, 29), new Stop(97.5f, 29), new Stop(97.5f, 20, "up"), new Stop(95, 20), new Stop(93.5f, 20), new Stop(93.5f, 14, "up"), new Stop(97, 14), new Stop(100.5f, 14), new Stop(100.5f, 9, "up"), new Stop(105.8f, 9) };
        /// <summary>The way through each level, by the level's id.</summary>
        static readonly System.Collections.Generic.Dictionary<string, Stop[]> Routes = new System.Collections.Generic.Dictionary<string, Stop[]> { { "sumeru_shrine", SumeruShrine }, { "kadali_forest", KadaliForest } };
        Stop[] route; Stage stage; float start; public int Next { get; private set; } public int Stuck { get; private set; } int tick;

        public Intent Think(GameFlow g)
        {
            tick++; var i = new Intent { JumpHeld = true }; if (stage != g.Stage) { stage = g.Stage; Next = Stuck = 0; start = g.G.PlayTime; if (stage is PlatformStage s) Routes.TryGetValue(s.Level.id, out route); }
            switch (g.Stage)
            {
                case LeapStage _: return default;
                case PlatformStage p: Walk(p, ref i); return i;
                case FlightStage f: Fly(f, ref i); return i;
                case SunStage _: i.JumpHeld = true; return i;
                case FallStage f: Fall(f, ref i); return i;
                case StillnessStage s: Gather(s, ref i); return i;
                default: i.Jump = tick % 30 == 0; return i;
            }
        }

        void Walk(PlatformStage w, ref Intent i)
        {
            var k = w.Hero; const int T = Tile.Size; if (w.G.PlayTime == start) { i.Jump = tick % 30 == 0; return; } if (Next >= route.Length) return;
            var q = route[Next]; float tx = q.X * T, ty = q.Row * T, dx = tx - k.X; bool there = false; Stuck++;
            if (q.How == "up" || q.How == "down") { if (k.Climbing || Math.Abs(dx) < 8) i.Y = q.How == "up" ? -1 : 1; else i.X = Math.Sign(dx); there = Math.Abs(k.Y - ty) < 3 && !k.Climbing && k.Grounded; }
            else
            {
                i.X = Math.Abs(dx) < 5 ? 0 : Math.Sign(dx); bool rise = ty < k.Y - 6; var m = w.Map; int row = TileMap.Cell(k.Y); float way = i.X; int Ahead(float d) => TileMap.Cell(k.X + way * d);
                bool drop = k.Grounded && Enumerable.Range(0, 3).All(r => m.At(Ahead(22), row + r) == ' '); bool edge = k.Grounded && m.At(Ahead(10), row) == ' ' && ty <= k.Y + 6, spike = m.At(Ahead(16), row - 1) == '^', wall = way != 0 && m.Solid(Ahead(14), row - 1);
                if (k.Grounded && (drop || edge || spike || wall || rise && Math.Abs(dx) < 70 && Math.Abs(dx) > 10)) i.Jump = true;
                var foe = w.Entities.OfType<Foe>().FirstOrDefault(e => !e.Defeated && Math.Abs(e.X - k.X) < 190 && Math.Abs(e.CenterY - k.Y + 25) < 44);
                if (foe != null) { int side = Math.Sign(foe.X - k.X); if (tick % 12 == 0) { if (side != k.Dir) i.X = side; i.Action = true; } if (Math.Abs(foe.X - k.X) < 130 && k.Grounded) i.X = side * .4f; }
                if (k.Grounded && w.Bolts.Any(b => b.X > k.X && b.X - k.X < 62 && Math.Abs(b.Y - k.Y + 28) < 40)) i.Jump = true;
                if (q.How == "lever" && Math.Abs(dx) < 12) i.Y = -1; there = Math.Abs(dx) < 9 && Math.Abs(k.Y - ty) < 4 && k.Grounded && (q.How != "lever" || w.Signals.Count > 0);
            }
            if (there) { Next++; Stuck = 0; }
        }

        static void Fall(FallStage s, ref Intent i)
        {
            float Risk(float x) { float r = Math.Abs(x - s.X) * .002f; foreach (var o in s.Things) { float d = Math.Abs(o.X - x); if (o.Kind == "bolt" && o.Wait > 0 && d < 44) r += 5; if (o.Kind == "storm" && o.Y > s.Y - 40 && o.Y < s.Y + 230 && d < 82) r += 4; if (o.Kind == "gust" && o.Y > s.Y - 20 && d < 30) r -= 1; } return r; }
            float best = s.X; for (float x = 40; x <= 600; x += 10) if (Risk(x) < Risk(best) - .01f) best = x; i.X = MathX.Clamp((best - s.X) / 20, -1, 1); i.Y = MathX.Clamp((90 - s.Y) / 20, -1, 1);
        }
        static void Gather(StillnessStage s, ref Intent i)
        {
            var life = s.Lives.Where(o => !o.Storm && !o.Still && o.X > 90).OrderBy(o => o.X).FirstOrDefault(); float tx = 200, ty = 200; if (life != null) { tx = Math.Min(400, life.X); ty = life.Flies ? life.Y : 245; }
            var cloud = s.Lives.FirstOrDefault(o => o.Storm && o.X > s.X - 80 && o.X < s.X + 190 && Math.Abs(o.Y - s.Y) < 60); if (cloud != null) { ty = cloud.Y > 150 ? cloud.Y - 95 : cloud.Y + 95; tx = s.X - 30; } i.X = MathX.Clamp((tx - s.X) / 20, -1, 1); i.Y = MathX.Clamp((ty - s.Y) / 20, -1, 1);
        }

        static void Fly(FlightStage s, ref Intent i)
        {
            float ty = 175; var wind = s.Things.FirstOrDefault(o => o.Kind == "wind" && o.X < 350 && o.X + 240 > 90); if (wind != null && s.Heat > .2f) ty = wind.Y;
            var h = s.Things.Where(o => (o.Kind == "fire" || o.Kind == "orb" || o.Kind == "spark" || o.Kind == "storm") && !o.Back && o.X > s.X - 15 && o.X < s.X + 165 && Math.Abs(o.Y - s.Y) < 42).OrderBy(o => o.X).FirstOrDefault();
            if (h != null) { if (h.Kind == "storm") ty = h.Y > s.Y ? s.Y - 90 : s.Y + 90; else if (h.X - s.X < 56) i.Action = true; } if (s.Boss != null && s.Boss.Lunging && s.Boss.X - s.X < 130) i.Action = true;
            if (s.Boss is Airavata a && a.Threat(s.X, s.Y) > 0) ty = s.Y > 160 ? 40 : 280;
            i.Y = MathX.Clamp((ty - s.Y) / 20, -1, 1); i.X = MathX.Clamp((130 - s.X) / 20, -1, 1);
        }
    }
}
