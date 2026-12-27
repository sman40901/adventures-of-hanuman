using System;
using System.Linq;
using Hanuman.Core;

namespace Hanuman.Tests
{
    /// <summary>A simple player that walks the "way" of each level, the same that Vayu shows. It proves a level can be finished and catches changes that break it.</summary>
    public sealed class Robot
    {
        System.Collections.Generic.List<WayData> route; Stage stage; float start; int say; public int Next { get; private set; } public int Stuck { get; private set; } int tick;

        public Intent Think(GameFlow g)
        {
            tick++; var i = new Intent { JumpHeld = true }; if (stage != g.Stage) { stage = g.Stage; Next = Stuck = 0; start = g.G.PlayTime; if (stage is PlatformStage s) route = s.Level.way; }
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
            var k = w.Hero; const int T = Tile.Size; if (w.G.PlayTime == start) { i.Jump = tick % 30 == 0; return; } if (Next >= route.Count) return;
            // Fallen down a floor: he asks Vayu for the way, so that the help is tested too.
            if (k.Grounded && Next > 0 && k.Y > Math.Max(route[Next].row, route[Next - 1].row) * T + 40) Next = Math.Min(Next, w.NextPlace());
            var q = route[Next]; float tx = q.x * T, ty = q.row * T, dx = tx - k.X; bool there = false; Stuck++;
            if (q.how == "up" || q.how == "down") { if (k.Climbing || Math.Abs(dx) < 8) i.Y = q.how == "up" ? -1 : 1; else i.X = Math.Sign(dx); there = Math.Abs(k.Y - ty) < 3 && !k.Climbing && k.Grounded; }
            else if (q.how == "fight") { there = Free(w); if (!there) Fight(w, tx, ref i); }
            else
            {
                if (q.how == "crawl") i.Y = 1; i.X = Math.Abs(dx) < 5 ? 0 : Math.Sign(dx); bool rise = ty < k.Y - 6; var m = w.Map; int row = TileMap.Cell(k.Y); float way = i.X; int Ahead(float d) => TileMap.Cell(k.X + way * d);
                bool drop = k.Grounded && Enumerable.Range(0, 3).All(r => m.At(Ahead(k.Vx * k.Vx > 11000 ? 22 : 14), row + r) == ' '); bool edge = k.Grounded && m.At(Ahead(10), row) == ' ' && ty <= k.Y + 6, spike = m.At(Ahead(16), row - 1) == '^' || m.At(Ahead(10), row) == ' ' && m.At(Ahead(10), row + 1) == '^', wall = way != 0 && m.Solid(Ahead(14), row - 1);
                if (k.Grounded && (drop || edge || spike || wall || rise && Math.Abs(dx) < 70 && Math.Abs(dx) > 10)) i.Jump = true;
                var foe = w.Entities.OfType<Foe>().FirstOrDefault(e => !e.Defeated && !e.Beaten && Math.Abs(e.X - k.X) < 190 && Math.Abs(e.CenterY - k.Y + 25) < 44);
                if (foe != null && q.how != "crawl") { int side = Math.Sign(foe.X - k.X); if (tick % 12 == 0) { if (side != k.Dir) i.X = side; i.Action = true; } if (Math.Abs(foe.X - k.X) < 130 && k.Grounded) i.X = side * .4f; }
                if (k.Grounded && w.Bolts.Any(b => b.X > k.X && b.X - k.X < 62 && Math.Abs(b.Y - k.Y + 28) < 40)) i.Jump = true;
                if (q.how == "lever" && Math.Abs(dx) < 12) i.Y = -1; there = Math.Abs(dx) < 9 && Math.Abs(k.Y - ty) < 4 && k.Grounded && (q.how != "lever" || w.Signals.Count > 0);
            }
            // Getting nowhere: a few steps back for a longer run.
            if (Stuck > 400 && Stuck % 400 < 45 && string.IsNullOrEmpty(q.how) && k.Grounded) { i.X = -Math.Sign(dx); i.Jump = false; }
            if (there) { Next++; Stuck = 0; } else if (Next > 0 && q.how != "fight" && Stuck > 0 && Stuck % (60 * 20) == 0) { Next--; }
        }

        /// <summary>Nothing here holds the exit shut any more.</summary>
        static bool Free(PlatformStage w) => w.Level.entities.Where(e => e.type == "exit").All(e => string.IsNullOrEmpty(e.needs) || w.Signals.Contains(e.needs));
        /// <summary>Keeps away from the nearest enemy, jumps over rushes and arrows, and strikes.</summary>
        void Fight(PlatformStage w, float home, ref Intent i)
        {
            var k = w.Hero; var foe = w.Entities.OfType<Foe>().Where(e => !e.Defeated && !e.Beaten).OrderBy(e => Math.Abs(e.X - k.X) + Math.Abs(e.Y - k.Y) * .5f).FirstOrDefault(); if (foe == null) { i.X = Math.Abs(home - k.X) < 12 ? 0 : Math.Sign(home - k.X); return; }
            // What does not work is not done for ever.
            float shift = Stuck / (60 * 15) % 4 * 22; float dx = foe.X - k.X, far = Math.Abs(dx); int side = dx < 0 ? -1 : 1; bool level = Math.Abs(foe.CenterY - k.Y + 34) < foe.Stats.hitH + 8; bool under = foe.Y > k.Y + 20, over = foe.CenterY < k.Y - 80; if (under) i.X = far < 200 ? -side : side; else if (over) i.X = far < 60 + shift ? -side : far > 130 + shift ? side : k.Dir != side ? side : 0; else if (far > 240 || !level && far > 60) i.X = side; else if (far < 105) i.X = -side; else if (k.Dir != side) i.X = side;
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
