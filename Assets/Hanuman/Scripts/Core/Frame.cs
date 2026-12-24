using System.Collections.Generic;

namespace Hanuman.Core
{
    public enum Paint { Lit, Unlit, Sky }

    /// <summary>One picture to draw. Units are screen pixels of the 640 x 360 image, y down.</summary>
    public struct SpriteCmd { public SheetData Sheet; public FrameData Image; public float X, Y, W, H; public int CropTop; public bool Flip; public Paint Paint; public float R, G, B, A; }
    public struct LightCmd { public float X, Y, Radius, Z, R, G, B; }

    /// <summary>
    /// A finished picture described as data. Stages fill it, and a renderer turns it into pixels.
    /// Pictures are drawn in list order, so what is added later covers what came before.
    /// </summary>
    public sealed class Frame
    {
        public const int Width = 640, Height = 360, PlayHeight = 316, MaxLights = 16;
        public readonly List<SpriteCmd> Sprites = new List<SpriteCmd>(1024);
        public readonly List<LightCmd> Lights = new List<LightCmd>(MaxLights);
        public Vec3 Ambient, Key, KeyDir, Tint;
        public float SunX, SunY, SunR, SunPower, Fade, Flash, ShakeX, ShakeY, Time;
        readonly ContentDb db; SheetData font, fx;
        public Frame(ContentDb content) { db = content; Clear(); }

        public void Clear() { Sprites.Clear(); Lights.Clear(); Ambient = new Vec3(.5f, .5f, .6f); Key = default; KeyDir = new Vec3(-.4f, -.6f, .7f); Tint = Vec3.One; SunPower = Fade = Flash = ShakeX = ShakeY = 0; }

        public void Sprite(SheetData s, FrameData f, float x, float y, bool flip = false, float alpha = 1, bool unlit = false, int cropTop = 0)
        {
            if (f == null) return; float px = MathX.Round(flip ? x - (f.w - f.ox) : x - f.ox), py = MathX.Round(y - f.oy) + cropTop;
            if (cropTop >= f.h || px > Width || py > Height || px + f.w < 0 || py + f.h - cropTop < 0) return;
            Sprites.Add(new SpriteCmd { Sheet = s, Image = f, X = px, Y = py, W = f.w, H = f.h - cropTop, CropTop = cropTop, Flip = flip, Paint = unlit || !s.lit ? Paint.Unlit : Paint.Lit, R = 1, G = 1, B = 1, A = alpha });
        }
        public void Sprite(string sheet, string image, float x, float y, bool flip = false) { var s = db.Sheet(sheet); Sprite(s, s.Frame(image), x, y, flip); }
        public void Clip(string sheet, string clip, float time, float x, float y, bool flip = false) { var s = db.Sheet(sheet); Sprite(s, s.At(clip, time), x, y, flip); }
        public void Rect(float x, float y, float w, float h, int rgb, float alpha = 1)
        {
            fx = fx ?? db.Sheet("fx"); var c = Vec3.Hex(rgb);
            Sprites.Add(new SpriteCmd { Sheet = fx, Image = fx.Frame("pixel"), X = MathX.Round(x), Y = MathX.Round(y), W = MathX.Round(w), H = MathX.Round(h), Paint = Paint.Unlit, R = c.X, G = c.Y, B = c.Z, A = alpha });
        }
        public void Sky(string image) { var s = db.Sheet("@" + image); Sprites.Add(new SpriteCmd { Sheet = s, Image = s.frames[0], W = Width, H = Height, Paint = Paint.Sky, R = 1, G = 1, B = 1, A = 1 }); }
        /// <summary>A backdrop that repeats sideways. scroll is how far it has moved.</summary>
        public void Layer(string image, float scroll, float y) { var s = db.Sheet("@" + image); var f = s.frames[0]; for (int x = -MathX.Mod(MathX.Round(scroll), f.w); x < Width; x += f.w) Sprite(s, f, x, y); }
        public void Light(float x, float y, float radius, float r, float g, float b, float z = 26) { if (Lights.Count < MaxLights && x > -radius && x < Width + radius && y > -radius && y < Height + radius) Lights.Add(new LightCmd { X = x, Y = y, Radius = radius, Z = z, R = r, G = g, B = b }); }
        public void Sun(float x, float y, float r) { SunX = x; SunY = y; SunR = r; SunPower = 1; }

        public static float TextWidth(string t, int size = 16) => t.Length * size * .4f;
        /// <summary>align: 0 left, .5 centre, 1 right. size: 16 or 32.</summary>
        public void Text(string t, float x, float y, int rgb = 0xffffff, float align = 0, int size = 16)
        {
            font = font ?? db.Sheet("font"); var c = Vec3.Hex(rgb); x -= TextWidth(t, size) * align;
            for (int i = 0; i < t.Length; i++) { var f = font.Frame("f" + size + "_" + (int)t[i]); if (f != null) Sprites.Add(new SpriteCmd { Sheet = font, Image = f, X = MathX.Round(x + i * size * .4f), Y = MathX.Round(y), W = f.w, H = f.h, Paint = Paint.Unlit, R = c.X, G = c.Y, B = c.Z, A = 1 }); }
        }
    }
}
