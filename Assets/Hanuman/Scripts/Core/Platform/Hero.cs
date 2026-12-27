using System;

namespace Hanuman.Core
{
    /// <summary>Hanuman on foot. X, Y is the point between his feet. He is twice "halfWidth" wide and as tall as his file says, or 22 tall while he makes himself small.</summary>
    public sealed class Hero
    {
        const float Little = 22; float HalfWidth => Small ? 8 : d.halfWidth; float FootWidth => HalfWidth - 2; float Big => d.tall;
        public float X, Y, Vx, Vy, Safe; public int Dir = 1; public bool Grounded, Climbing, WantsUp;
        /// <summary>As small as a cat: he fits under low stone, and guards do not notice him.</summary>
        public bool Small { get; private set; } float size = 1; float Tall => Small ? Little : Big;
        /// <summary>The middle and the top of him, for whatever hits him.</summary>
        public float Middle => Y - Tall / 2; public float Top => Y - Tall + 2;
        public bool Throwing => throwing > .1f;
        readonly HeroData d; readonly SheetData sheet; float throwing, stun, coyote, buffer, stride, solidX, solidY; bool loose;

        public Hero(HeroData data, SheetData art, float x, float y) { d = data; sheet = art; X = solidX = x; Y = solidY = y; Grounded = true; }

        /// <summary>The last firm ground away from spikes.</summary>
        public float FirmX => solidX; public float FirmY => solidY;

        public void Hurt(PlatformStage w, int push, int damage)
        {
            if (Safe > 0 || !w.G.Harm(damage)) return; Safe = d.safeTime; w.G.Shake = .3f; w.G.Play("hurt"); stun = .3f; Climbing = false; Vx = push * 120; Vy = -150;
        }

        bool WallAt(PlatformStage w, float x, float y) { for (float h = 2; ; h = Math.Min(h + 26, Tall - 2)) { float yy = y - h; if (w.Map.SolidPixel(x, yy) || w.Blocked(x, yy)) return true; if (h >= Tall - 2) return false; } }

        public void Step(PlatformStage w, Intent i, float dt)
        {
            int ix = MathX.Abs(i.X) > .3f ? MathX.Sign(i.X) : 0, iy = MathX.Abs(i.Y) > .45f ? MathX.Sign(i.Y) : 0;
            WantsUp = iy < 0; Safe -= dt; throwing -= dt; stun -= dt; coyote -= dt; buffer = i.Jump ? d.jumpBuffer : buffer - dt;
            if (d.shrinks) { bool under = Small && (w.Map.SolidPixel(X - FootWidth, Y - Big + 4) || w.Map.SolidPixel(X + FootWidth, Y - Big + 4) || w.Map.SolidPixel(X - FootWidth, Y - Little - 6) || w.Map.SolidPixel(X + FootWidth, Y - Little - 6)), small = !Climbing && (under || iy > 0 && !Ladder(w, Y + 4)); if (small != Small) { Small = small; w.G.Play("air"); w.G.Burst(X, Y - 20, 10, GameContext.Fire, 70, 0); } } size = MathX.Follow(size, Small ? .36f : 1, 16, dt);
            if (!Climbing && stun <= 0 && iy != 0 && throwing <= 0) GrabLadder(w, iy);
            if (Climbing) Climb(w, ix, iy, dt); else Move(w, i, ix, iy, dt);
            X = MathX.Clamp(X, 10, w.Map.W * Tile.Size - 10);
            // On the way up he is safe, so a jump at the last moment still clears them.
            if (Vy >= 0 && w.Map.AtPixel(X, Y - 6) == Tile.Spikes || Y > w.Map.H * Tile.Size + 80)
            {
                Safe = 0; Hurt(w, 0, w.Level.hazardDamage); w.G.Burst(X, Y - 20, 12, GameContext.Blood); if (w.G.Strength > 0) { X = solidX; Y = solidY; Vx = Vy = 0; } w.G.Falls++; w.G.Say(w.Level.spikeText);
            }
        }

        bool Ridden => !string.IsNullOrEmpty(d.rider);
        bool Ladder(PlatformStage w, float y) => w.Map.AtPixel(X, y) == Tile.Ladder;
        void GrabLadder(PlatformStage w, int iy)
        {
            float middle = TileMap.Cell(X) * Tile.Size + 16; if (MathX.Abs(X - middle) >= 12 || !Ladder(w, iy < 0 ? Y - 8 : Y + 4)) return;
            Climbing = true; X = middle; Vx = Vy = 0; if (iy > 0) Y += 3;
        }
        void Climb(PlatformStage w, int ix, int iy, float dt)
        {
            const int S = Tile.Size; Y += iy * d.climbSpeed * dt; stride += iy * dt * 7; loose = false; Grounded = false;
            if (iy < 0 && !Ladder(w, Y - 3)) { Y = TileMap.Cell(Y) * S; Climbing = false; Grounded = true; }
            else if (iy > 0) { if (w.Map.SolidPixel(X, Y)) { Y = TileMap.Cell(Y) * S; Climbing = false; } else if (!Ladder(w, Y - 6) && !Ladder(w, Y + 6)) Climbing = false; }
            if (!Climbing) return;
            if (buffer > 0) { buffer = 0; Climbing = false; Vy = ix != 0 ? -210 : 0; Vx = ix * 100; } else if (ix != 0 && iy == 0 && !WallAt(w, X + ix * 20, Y)) { Climbing = false; Vx = ix * 60; }
        }

        void Move(PlatformStage w, Intent i, int ix, int iy, float dt)
        {
            const int S = Tile.Size;
            if (stun <= 0) { Vx = MathX.Toward(Vx, Throwing && Grounded && !Ridden ? 0 : ix * d.runSpeed * (Small ? .8f : 1), (Grounded ? d.groundAccel : d.airAccel) * dt); if (ix != 0 && throwing <= 0) Dir = ix; }
            if (buffer > 0 && (Grounded || coyote > 0)) { Vy = -d.jumpSpeed * (Small ? .7f : 1); Grounded = false; coyote = buffer = 0; w.G.Play("jump"); w.G.Burst(X, Y, 4, GameContext.Dust, 40, 60); }
            if (!i.JumpHeld && Vy < -150) Vy += d.shortHop * dt; Vy = Math.Min(Vy + d.gravity * dt, d.maxFall);
            if (i.Action && !Small && throwing <= 0 && w.Shots.Count < d.maxStones) { throwing = d.throwTime; loose = true; }
            if (loose && throwing < d.throwTime * .6f) { loose = false; w.G.Play("hit"); w.Shots.Add(new Shot { X = X + Dir * 16, Y = Y - Big * .64f + (Ridden ? d.riderY * .8f + 34 : 0), Vx = Dir * d.throwSpeed + Vx * .3f, Vy = -14 + (iy < 0 ? -130 : 0), Gravity = d.stoneGravity, Clip = string.IsNullOrEmpty(d.shot) ? "stone" : d.shot, Damage = w.G.HeroDamage }); }

            X += Vx * dt; if (Vx != 0 && WallAt(w, X + MathX.Sign(Vx) * HalfWidth, Y)) { X -= Vx * dt; Vx = 0; }
            float before = Y; Y += Vy * dt; bool was = Grounded; Grounded = false;
            for (int side = -1; side <= 1; side += 2)
            {
                int tx = TileMap.Cell(X + side * FootWidth), ty = TileMap.Cell(Y);
                if (Vy >= 0)
                {
                    char c = w.Map.At(tx, ty); int top = ty * S; bool floor = w.Map.Solid(tx, ty) || c == Tile.Plank || c == Tile.Ladder && w.Map.At(tx, ty - 1) != Tile.Ladder;
                    if (floor && before <= top + 1) { if (!was && !Grounded && before < top - 1) { w.G.Play("step"); w.G.Burst(X, top, 4, GameContext.Dust, 40, 60); } Y = top; Vy = 0; Grounded = true; }
                }
                else if (w.Map.Solid(tx, TileMap.Cell(Y - Tall))) { Y = (TileMap.Cell(Y - Tall) + 1) * S + Tall + .5f; Vy = 0; }
            }
            if (!Grounded) return; coyote = d.coyoteTime; stride += MathX.Abs(Vx) * dt * .125f;
            // Remember the last firm ground away from spikes, to return to after a fall.
            int cx = TileMap.Cell(X), cy = TileMap.Cell(Y); if (w.Map.Solid(cx, cy) && !w.Map.Solid(cx, cy - 1) && w.Map.At(cx - 1, cy - 1) != Tile.Spikes && w.Map.At(cx, cy - 1) != Tile.Spikes && w.Map.At(cx + 1, cy - 1) != Tile.Spikes) { solidX = X; solidY = Y; }
        }

        public void Draw(Frame f, float x, float y, float time, FrameData rider = null)
        {
            if (Safe > 0 && MathX.Mod(MathX.Floor(Safe * 16), 2) == 1) return;
            FrameData p = stun > 0 ? sheet.At("hurt", 0) : Climbing ? sheet.Step("climb", MathX.Floor(stride)) : throwing > 0 ? sheet.Step("throw", MathX.Floor((1 - throwing / d.throwTime) * 4))
                : !Grounded ? sheet.At(Vy < 40 ? "jump" : "fall", 0) : MathX.Abs(Vx) > 14 ? sheet.Step("run", MathX.Floor(stride)) : sheet.At("idle", time);
            if (Grounded) f.Shadow(x, y, 34 * size);
            if (d.burning) { float tx = x - Dir * 26 * size, ty = y - 34 * size; f.Glow(tx, ty, 46, 0xff7a28, .5f); f.Clip("fx", "flame", time, tx, ty + 12); f.Light(tx, ty, 170, 1.7f, .9f, .4f); }
            if (rider != null) { f.Sprite(rider.Home(null), rider, x + d.riderX * Dir, y + d.riderY, Dir < 0); f.Scale(.8f, x + d.riderX * Dir, y + d.riderY); }
            f.Sprite(sheet, p, x, y, Dir < 0); f.Scale(size, x, y);
        }
    }
}
