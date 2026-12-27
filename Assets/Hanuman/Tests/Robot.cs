using System;
using System.Linq;
using Hanuman.Core;

namespace Hanuman.Tests
{
    /// <summary>A simple player that walks a list of points. It proves a level can be finished and catches changes that break it.</summary>
    public sealed class Robot
    {
        /// <summary>One place to reach: column, the row of the floor under it, and how ("" walk, "up"/"down" ladder, "lever", "crawl" small, "fight" until the way is free).</summary>
        public struct Stop { public float X, Row; public string How; public Stop(float x, float row, string how = "") { X = x; Row = row; How = how; } }
        public static readonly Stop[] SumeruShrine = {
            new Stop(12, 22), new Stop(28.5f, 22), new Stop(28.5f, 17, "up"), new Stop(39.4f, 17), new Stop(41.5f, 17), new Stop(43.5f, 17), new Stop(46, 17), new Stop(60.5f, 17, "lever"), new Stop(58.5f, 17), new Stop(58.5f, 12, "up"),
            new Stop(46.6f, 12), new Stop(44.9f, 10), new Stop(43, 12), new Stop(35.6f, 12), new Stop(34, 11), new Stop(32, 12), new Stop(23.5f, 12), new Stop(25.5f, 12), new Stop(25.5f, 17, "down"), new Stop(28.5f, 17), new Stop(28.5f, 22, "down"),
            new Stop(35.5f, 22), new Stop(38.5f, 20), new Stop(42.5f, 22), new Stop(47.5f, 21), new Stop(49.5f, 20), new Stop(52, 22), new Stop(56, 22), new Stop(64, 22), new Stop(68.5f, 22), new Stop(68.5f, 18, "up"), new Stop(71.5f, 17), new Stop(73, 15), new Stop(74.5f, 15), new Stop(74.5f, 10, "up"), new Stop(82, 10), new Stop(86, 9), new Stop(98.5f, 8) };
        public static readonly Stop[] KadaliForest = {
            new Stop(10, 32), new Stop(20, 31), new Stop(29.5f, 30), new Stop(33, 30), new Stop(35.5f, 29), new Stop(38.5f, 30), new Stop(40.5f, 30), new Stop(40.5f, 26, "up"), new Stop(44.4f, 26), new Stop(46.6f, 24), new Stop(49.4f, 24), new Stop(51.6f, 23), new Stop(55, 24), new Stop(58.8f, 30), new Stop(59.6f, 30), new Stop(66, 30), new Stop(75.3f, 30),
            new Stop(79, 29), new Stop(82, 28), new Stop(85, 29), new Stop(97.5f, 29), new Stop(97.5f, 20, "up"), new Stop(95, 20), new Stop(93.5f, 20), new Stop(93.5f, 14, "up"), new Stop(97, 14), new Stop(100.5f, 14), new Stop(100.5f, 9, "up"), new Stop(105.8f, 9) };
        /// <summary>The way through each level, by the level's id.</summary>
        static readonly System.Collections.Generic.Dictionary<string, Stop[]> Routes = new System.Collections.Generic.Dictionary<string, Stop[]> {
            { "sumeru_shrine", SumeruShrine }, { "kadali_forest", KadaliForest },
            { "hermitage", new[] { new Stop(7, 18), new Stop(12.2f, 15), new Stop(16.5f, 12), new Stop(20.5f, 18), new Stop(27, 16), new Stop(32, 16), new Stop(39.5f, 14), new Stop(44, 18), new Stop(53, 18), new Stop(58, 15), new Stop(63.5f, 12), new Stop(70, 15), new Stop(79, 18), new Stop(82, 15), new Stop(87, 13), new Stop(93, 18) } },
            { "way_home", new[] { new Stop(14, 16), new Stop(17, 15), new Stop(26, 14), new Stop(29.8f, 14), new Stop(40, 14), new Stop(56, 17), new Stop(66, 15), new Stop(69.8f, 15), new Stop(81, 15) } },
            { "dead_forest", new[] { new Stop(17, 18), new Stop(21.6f, 17), new Stop(34, 17), new Stop(37.9f, 17), new Stop(41.7f, 18), new Stop(52, 18), new Stop(54, 16), new Stop(59.7f, 17), new Stop(66, 17), new Stop(72, 18), new Stop(80, 18, "fight"), new Stop(90, 18) } },
            { "riksha_cave", new[] { new Stop(13.5f, 10), new Stop(13.5f, 17, "down"), new Stop(19, 17), new Stop(21.5f, 14), new Stop(24, 17), new Stop(29.5f, 17), new Stop(32.5f, 17), new Stop(32.5f, 25, "down"), new Stop(39, 25), new Stop(42, 22), new Stop(45, 25), new Stop(51, 25), new Stop(59, 25, "crawl"), new Stop(65, 25), new Stop(68, 22), new Stop(70.5f, 25), new Stop(82, 25) } },
            { "golden_wall", new[] { new Stop(14, 20), new Stop(17.9f, 19), new Stop(21.7f, 19), new Stop(36, 19), new Stop(39.9f, 18), new Stop(43.7f, 19), new Stop(48, 19), new Stop(61.5f, 19, "crawl"), new Stop(67, 19), new Stop(71.5f, 19, "crawl"), new Stop(83, 19), new Stop(92, 19, "fight"), new Stop(102, 19) } },
            { "ravanas_palace", new[] { new Stop(37, 31), new Stop(40.5f, 31), new Stop(45, 31, "crawl"), new Stop(57, 31), new Stop(61.5f, 31), new Stop(86.5f, 31), new Stop(86.5f, 21, "up"), new Stop(64.8f, 21), new Stop(60, 21, "crawl"), new Stop(43.5f, 21), new Stop(41.5f, 18), new Stop(39, 21), new Stop(13, 21), new Stop(22.5f, 21), new Stop(22.5f, 11, "up"), new Stop(61, 11), new Stop(87.5f, 11) } },
            { "ashoka_grove", new[] { new Stop(13, 16), new Stop(30, 16, "fight"), new Stop(57, 16) } },
            { "gate_arch", new[] { new Stop(13, 16), new Stop(30, 16, "fight"), new Stop(57, 16) } },
            { "indrajit_field", new[] { new Stop(10, 16), new Stop(24, 16, "fight"), new Stop(46, 16) } },
            { "burning_lanka", new[] { new Stop(20, 20), new Stop(22.9f, 18), new Stop(25.7f, 18), new Stop(40, 18), new Stop(42.9f, 17), new Stop(45.7f, 20), new Stop(58, 20), new Stop(60.9f, 18), new Stop(63.7f, 17), new Stop(78, 17), new Stop(81.4f, 17), new Stop(84.8f, 20), new Stop(110, 20) } },
            { "war_field", new[] { new Stop(13, 16), new Stop(32, 16, "fight"), new Stop(61, 16) } },
            { "ravana_field", new[] { new Stop(10, 16), new Stop(26, 16, "fight"), new Stop(50, 16) } },
            { "last_battle", new[] { new Stop(13, 16), new Stop(32, 16, "fight"), new Stop(61, 16) } } };
        public static bool Knows(string level) => Routes.ContainsKey(level);
        Stop[] route; Stage stage; float start; int say; public int Next { get; private set; } public int Stuck { get; private set; } int tick;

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
                case GiftsStage s: Catch(s, ref i); return i;
                case LessonStage s: if (s.Listening && tick % 16 < 8) { int way = s.Verse[Math.Min(s.Said, s.Verse.Count - 1)]; if (tick % 16 == 0) say = way; i.X = say == 1 ? 1 : say == 3 ? -1 : 0; i.Y = say == 2 ? 1 : say == 0 ? -1 : 0; } return i;
                default: i.Jump = tick % 30 == 0; return i;
            }
        }

        void Walk(PlatformStage w, ref Intent i)
        {
            var k = w.Hero; const int T = Tile.Size; if (w.G.PlayTime == start) { i.Jump = tick % 30 == 0; return; } if (Next >= route.Length) return;
            var q = route[Next]; float tx = q.X * T, ty = q.Row * T, dx = tx - k.X; bool there = false; Stuck++;
            if (q.How == "up" || q.How == "down") { if (k.Climbing || Math.Abs(dx) < 8) i.Y = q.How == "up" ? -1 : 1; else i.X = Math.Sign(dx); there = Math.Abs(k.Y - ty) < 3 && !k.Climbing && k.Grounded; }
            else if (q.How == "fight") { there = Free(w); if (!there) Fight(w, tx, ref i); }
            else
            {
                if (q.How == "crawl") i.Y = 1; i.X = Math.Abs(dx) < 5 ? 0 : Math.Sign(dx); bool rise = ty < k.Y - 6; var m = w.Map; int row = TileMap.Cell(k.Y); float way = i.X; int Ahead(float d) => TileMap.Cell(k.X + way * d);
                bool drop = k.Grounded && Enumerable.Range(0, 3).All(r => m.At(Ahead(k.Vx * k.Vx > 11000 ? 22 : 14), row + r) == ' '); bool edge = k.Grounded && m.At(Ahead(10), row) == ' ' && ty <= k.Y + 6, spike = m.At(Ahead(16), row - 1) == '^', wall = way != 0 && m.Solid(Ahead(14), row - 1);
                if (k.Grounded && (drop || edge || spike || wall || rise && Math.Abs(dx) < 70 && Math.Abs(dx) > 10)) i.Jump = true;
                var foe = w.Entities.OfType<Foe>().FirstOrDefault(e => !e.Defeated && !e.Beaten && Math.Abs(e.X - k.X) < 190 && Math.Abs(e.CenterY - k.Y + 25) < 44);
                if (foe != null && q.How != "crawl") { int side = Math.Sign(foe.X - k.X); if (tick % 12 == 0) { if (side != k.Dir) i.X = side; i.Action = true; } if (Math.Abs(foe.X - k.X) < 130 && k.Grounded) i.X = side * .4f; }
                if (k.Grounded && w.Bolts.Any(b => b.X > k.X && b.X - k.X < 62 && Math.Abs(b.Y - k.Y + 28) < 40)) i.Jump = true;
                if (q.How == "lever" && Math.Abs(dx) < 12) i.Y = -1; there = Math.Abs(dx) < 9 && Math.Abs(k.Y - ty) < 4 && k.Grounded && (q.How != "lever" || w.Signals.Count > 0);
            }
            if (there) { Next++; Stuck = 0; } else if (Next > 0 && q.How != "fight" && Stuck > 0 && Stuck % (60 * 20) == 0) { Next--; }
        }

        /// <summary>Nothing here holds the exit shut any more.</summary>
        static bool Free(PlatformStage w) => w.Level.entities.Where(e => e.type == "exit").All(e => string.IsNullOrEmpty(e.needs) || w.Signals.Contains(e.needs));
        /// <summary>Keeps away from the nearest enemy, jumps over rushes and arrows, and strikes.</summary>
        void Fight(PlatformStage w, float home, ref Intent i)
        {
            var k = w.Hero; var foe = w.Entities.OfType<Foe>().Where(e => !e.Defeated && !e.Beaten).OrderBy(e => Math.Abs(e.X - k.X) + Math.Abs(e.Y - k.Y) * .5f).FirstOrDefault(); if (foe == null) { i.X = Math.Abs(home - k.X) < 12 ? 0 : Math.Sign(home - k.X); return; }
            float dx = foe.X - k.X, far = Math.Abs(dx); int side = dx < 0 ? -1 : 1; bool level = Math.Abs(foe.CenterY - k.Y + 34) < foe.Stats.hitH + 8; bool under = foe.Y > k.Y + 20, over = foe.CenterY < k.Y - 80; if (under) i.X = far < 200 ? -side : side; else if (over) i.X = far < 60 ? -side : far > 130 ? side : k.Dir != side ? side : 0; else if (far > 240 || !level && far > 60) i.X = side; else if (far < 105) i.X = -side; else if (k.Dir != side) i.X = side;
            if (k.X < 90 && i.X < 0 || k.X > w.Map.W * Tile.Size - 90 && i.X > 0) { i.X = -i.X; i.Jump = true; }
            if (level && k.Dir == side && tick % 10 == 0) i.Action = true; bool above = !level && foe.CenterY < k.Y - 60; if (above && far < 170 && tick % 40 == 0) i.Jump = true; if (above && far > 25 && k.Dir == side && tick % 10 == 0) { i.Action = true; if (foe.CenterY < k.Y - 90) i.Y = -1; } if (far < 120 && foe.Clip == foe.Stats.attackClip && !foe.Alert && !foe.InAir) i.Jump = true;
            if (k.Grounded && w.Bolts.Any(b => Math.Sign(k.X - b.X) == Math.Sign(b.Vx) && Math.Abs(b.X - k.X) < 70 && Math.Abs(b.Y - k.Y + 28) < 46)) i.Jump = true;
        }
        static void Catch(GiftsStage s, ref Intent i)
        {
            float bx = 0, by = 0, best = 1e9f; for (int a = 0; a < 17; a++) { float ux = a == 16 ? 0 : (float)Math.Cos(a * Math.PI / 8), uy = a == 16 ? 0 : (float)Math.Sin(a * Math.PI / 8), x = MathX.Clamp(s.X + ux * 50, 34, 606), y = MathX.Clamp(s.Y + uy * 50, 60, 284), r = MathX.Len(s.GiftX - x, s.GiftY - y) * .01f; if (!s.Has) foreach (var o in s.Drops) for (float t = 0; t < .5f; t += .1f) { float d = MathX.Len(o.X + o.Vx * t - s.X - ux * 200 * t, o.Y + o.Vy * t - s.Y - uy * 200 * t); if (d < 44) r += (44 - d) * .1f; } if (r < best) { best = r; bx = ux; by = uy; } }
            i.X = bx; i.Y = by;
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
            var h = s.Things.Where(o => (o.Kind == "fire" || o.Kind == "orb" || o.Kind == "spark" || o.Kind == "arrow" || o.Kind == "storm") && !o.Back && o.X > s.X - 15 && o.X < s.X + 165 && Math.Abs(o.Y - s.Y) < 42).OrderBy(o => o.X).FirstOrDefault();
            if (h != null) { if (h.Kind == "storm") ty = h.Y > s.Y ? s.Y - 90 : s.Y + 90; else if (h.X - s.X < 56) i.Action = true; } if (s.Boss != null && s.Boss.Lunging && s.Boss.X - s.X < 130) i.Action = true;
            if (s.Boss is Mainaka) { i.X = MathX.Clamp((s.Boss.X - s.X) / 20, -1, 1); i.Y = 1; return; }
            if (s.Boss is Surasa n) { bool open = n.Open; i.ActionHeld = i.JumpHeld = !open; i.X = MathX.Clamp(((open ? n.X - 40 : 330) - s.X) / 20, -1, 1); i.Y = MathX.Clamp((n.Y + 8 - s.Y) / 20, -1, 1); return; }
            if (s.Boss is Simhika m && m.Open && MathX.Len(s.X - m.X + 40, s.Y - m.Y - 6) < 95) i.Action = true;
            if (s.Boss is Airavata a && a.Threat(s.X, s.Y) > 0) ty = s.Y > 160 ? 40 : 280;
            i.Y = MathX.Clamp((ty - s.Y) / 20, -1, 1); i.X = MathX.Clamp((130 - s.X) / 20, -1, 1);
        }
    }
}
