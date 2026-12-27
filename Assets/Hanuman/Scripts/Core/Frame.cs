using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>Lit pictures take light and shadow, Unlit ones show as they are, Glow ones add their light to what is behind them.</summary>
    public enum Paint { Lit, Unlit, Sky, Glow }

    /// <summary>One picture to draw. X, Y, W, H are pixels of the 640 x 360 view, y down; CropTop counts picture pixels.</summary>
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
        /// <summary>How finely the picture is drawn, from the look in use.</summary>
        public readonly LookData Look; readonly ContentDb db; SheetData font, fx;
        public Frame(ContentDb content) { db = content; Look = content.Look; Clear(); }
        // Positions rest on drawn pixels, so nothing shimmers.
        float Snap(float v) => MathX.Round(v * Look.pixels) / (float)Look.pixels;

        public void Clear() { Sprites.Clear(); Lights.Clear(); Ambient = new Vec3(.5f, .5f, .6f); Key = default; KeyDir = new Vec3(-.4f, -.6f, .7f); Tint = Vec3.One; SunPower = Fade = Flash = ShakeX = ShakeY = 0; }

        public void Sprite(SheetData s, FrameData f, float x, float y, bool flip = false, float alpha = 1, bool unlit = false, int cropTop = 0)
        {
            if (f == null) return; s = f.Home(s); float k = 1f / s.scale, w = f.w * k, h = f.h * k, px = Snap(flip ? x - (f.w - f.ox) * k : x - f.ox * k), py = Snap(y - f.oy * k) + cropTop;
            if (cropTop >= h || px > Width || py > Height || px + w < 0 || py + h - cropTop < 0) return;
            Sprites.Add(new SpriteCmd { Sheet = s, Image = f, X = px, Y = py, W = w, H = h - cropTop, CropTop = cropTop * s.scale, Flip = flip, Paint = unlit || !s.lit ? Paint.Unlit : Paint.Lit, R = 1, G = 1, B = 1, A = alpha });
        }
        public void Sprite(string sheet, string image, float x, float y, bool flip = false) { var s = db.Sheet(sheet); Sprite(s, s.Frame(image), x, y, flip); }
        public void Clip(string sheet, string clip, float time, float x, float y, bool flip = false) { var s = db.Sheet(sheet); Sprite(s, s.At(clip, time), x, y, flip); }
        /// <summary>Colours the picture added last. Below 1 darkens.</summary>
        public void Dye(Vec3 c, float alpha = 1) { if (Sprites.Count == 0) return; var s = Sprites[Sprites.Count - 1]; s.R *= c.X; s.G *= c.Y; s.B *= c.Z; s.A *= alpha; Sprites[Sprites.Count - 1] = s; }
        /// <summary>Makes the picture added last larger or smaller around a point.</summary>
        public void Scale(float k, float x, float y) { if (Sprites.Count == 0 || k == 1) return; var s = Sprites[Sprites.Count - 1]; s.X = Snap(x + (s.X - x) * k); s.Y = Snap(y + (s.Y - y) * k); s.W *= k; s.H *= k; Sprites[Sprites.Count - 1] = s; }
        /// <summary>An arrow in flight, pointing where it goes.</summary>
        public void Arrow(float x, float y, float vx, float vy, int rgb = 0xffe0a0)
        {
            float l = MathX.Len(vx, vy); if (l < 1) return; vx /= l; vy /= l; Glow(x, y, 12, rgb, .4f); for (int i = 0; i < 15; i++) Rect(x - vx * i * 2, y - vy * i * 2, 2, 2, i < 3 ? 0xffffff : i > 11 ? 0xb03020 : rgb);
        }
        public void Rect(float x, float y, float w, float h, int rgb, float alpha = 1)
        {
            Stretch("pixel", MathX.Round(x), MathX.Round(y), MathX.Round(w), MathX.Round(h), rgb, alpha, false);
        }
        /// <summary>A picture of the "fx" sheet pulled to a size and coloured. A look whose fx sheet lacks it shows nothing.</summary>
        public void Stretch(string image, float x, float y, float w, float h, int rgb, float alpha, bool glow = true, bool flip = false)
        {
            fx = fx ?? db.Sheet("fx"); var im = fx.Frame(image); if (im == null || alpha <= 0 || x > Width || y > Height || x + w < 0 || y + h < 0) return; var c = Vec3.Hex(rgb);
            Sprites.Add(new SpriteCmd { Sheet = im.Home(fx), Image = im, X = Snap(x), Y = Snap(y), W = Snap(w), H = Snap(h), Flip = flip, Paint = glow ? Paint.Glow : Paint.Unlit, R = c.X, G = c.Y, B = c.Z, A = alpha });
        }
        /// <summary>A soft ball of light that adds to the picture.</summary>
        public void Glow(float x, float y, float radius, int rgb, float alpha) => Stretch("glow", x - radius, y - radius, radius * 2, radius * 2, rgb, alpha);
        /// <summary>The soft dark patch under someone standing at x, y.</summary>
        public void Shadow(float x, float y, float width) => Stretch("glow", x - width / 2, y - 4, width, 8, 0x080410, .75f, false);
        public void Sky(string image) { var s = db.Sheet("@" + image); Sprites.Add(new SpriteCmd { Sheet = s, Image = s.frames[0], W = Width, H = Height, Paint = Paint.Sky, R = 1, G = 1, B = 1, A = 1 }); }
        /// <summary>A backdrop that repeats sideways. scroll is how far it has moved.</summary>
        public void Layer(string image, float scroll, float y, float dark = 0) { var s = db.Sheet("@" + image); var f = s.frames[0]; float w = f.w / (float)s.scale; for (float x = -(scroll - (float)System.Math.Floor(scroll / w) * w); x < Width; x += w) { int n = Sprites.Count; Sprite(s, f, x, y); if (dark > 0 && Sprites.Count > n) Dye(new Vec3(1 - dark, 1 - dark, 1 - dark)); } }
        public void Light(float x, float y, float radius, float r, float g, float b, float z = 26) { if (Lights.Count < MaxLights && x > -radius && x < Width + radius && y > -radius && y < Height + radius) Lights.Add(new LightCmd { X = x, Y = y, Radius = radius, Z = z, R = r, G = g, B = b }); }
        public void Sun(float x, float y, float r) { SunX = x; SunY = y; SunR = r; SunPower = 1; }

        public static float TextWidth(string t, int size = 16) => t.Length * size * .4f;
        /// <summary>align: 0 left, .5 centre, 1 right. size: 16 or 32.</summary>
        public void Text(string t, float x, float y, int rgb = 0xffffff, float align = 0, int size = 16)
        {
            font = font ?? db.Sheet("font"); var c = Vec3.Hex(rgb); x -= TextWidth(t, size) * align;
            for (int i = 0; i < t.Length; i++) { var f = font.Frame("f" + size + "_" + (int)t[i]); if (f == null) continue; var s = f.Home(font); Sprites.Add(new SpriteCmd { Sheet = s, Image = f, X = Snap(MathX.Round(x + i * size * .4f)), Y = MathX.Round(y), W = f.w / (float)s.scale, H = f.h / (float)s.scale, Paint = Paint.Unlit, R = c.X, G = c.Y, B = c.Z, A = 1 }); }
        }
    }
}
