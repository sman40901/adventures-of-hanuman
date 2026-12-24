using System;

namespace Hanuman.Core
{
    /// <summary>Lets plain PNG files work as art without extra files.</summary>
    public static class ArtTools
    {
        /// <summary>
        /// Reads "wolf@64x48" as sheet "wolf" cut into 64 x 48 cells. The first row becomes the clip "walk", the second "attack", the third "hurt", and later rows "row4", "row5" and so on.
        /// The anchor is the bottom centre of a cell. filled says whether a cell has anything in it, so short rows work.
        /// </summary>
        public static SheetData Grid(string file, int width, int height, Func<int, int, bool> filled = null)
        {
            int at = file.LastIndexOf('@'); if (at <= 0) return null; var size = file.Substring(at + 1).Split('x');
            if (size.Length != 2 || !int.TryParse(size[0], out int w) || !int.TryParse(size[1], out int h) || w <= 0 || h <= 0) throw new ContentException($"{file}: write the cell size as name@64x48");
            var s = new SheetData { name = file.Substring(0, at), width = width, height = height }; string[] names = { "walk", "attack", "hurt" };
            for (int r = 0; r < height / h; r++)
            {
                var clip = new ClipData { name = r < names.Length ? names[r] : "row" + (r + 1) };
                for (int c = 0; c < width / w; c++) if (filled == null || filled(c, r)) { string n = clip.name + "_" + c; s.frames.Add(new FrameData { name = n, x = c * w, y = r * h, w = w, h = h, ox = w / 2, oy = h }); clip.frames.Add(n); }
                if (clip.frames.Count > 0) s.clips.Add(clip);
            }
            return s;
        }

        /// <summary>
        /// Guesses a normal map from a flat picture: the outline rounds off and light areas stand forward. Good enough to catch torchlight; hand-made maps look better.
        /// Pixels are RGBA bytes, first row at the top. In the result red and green hold the direction (green is down) and blue holds the shine.
        /// </summary>
        public static byte[] NormalMap(byte[] rgba, int w, int h, float round = 6, float detail = 3, float shine = .25f)
        {
            var height = new float[w * h]; bool Ink(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && rgba[(y * w + x) * 4 + 3] > 20;
            // Distance to the edge by two sweeps, then a dome shape from it.
            var d = new float[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) d[y * w + x] = Ink(x, y) ? 1e6f : 0;
            float Get(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0 : d[y * w + x];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (d[y * w + x] > 0) d[y * w + x] = Math.Min(d[y * w + x], Math.Min(Math.Min(Get(x - 1, y), Get(x, y - 1)) + 1, Math.Min(Get(x - 1, y - 1), Get(x + 1, y - 1)) + 1.41f));
            for (int y = h - 1; y >= 0; y--) for (int x = w - 1; x >= 0; x--) if (d[y * w + x] > 0) d[y * w + x] = Math.Min(d[y * w + x], Math.Min(Math.Min(Get(x + 1, y), Get(x, y + 1)) + 1, Math.Min(Get(x + 1, y + 1), Get(x - 1, y + 1)) + 1.41f));
            for (int i = 0; i < w * h; i++) { float k = 1 - MathX.Clamp(d[i] / round), light = (rgba[i * 4] * .3f + rgba[i * 4 + 1] * .59f + rgba[i * 4 + 2] * .11f) / 255; height[i] = (float)Math.Sqrt(1 - k * k) * round + light * detail; }
            float H(int x, int y, float own) => Ink(x, y) ? height[y * w + x] : own * .5f; var o = new byte[w * h * 4];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x; if (!Ink(x, y)) continue; float own = height[i], nx = (H(x - 1, y, own) - H(x + 1, y, own)) * .5f, ny = (H(x, y - 1, own) - H(x, y + 1, own)) * .5f, l = (float)Math.Sqrt(nx * nx + ny * ny + 1);
                o[i * 4] = (byte)(128 + nx / l * 127); o[i * 4 + 1] = (byte)(128 + ny / l * 127); o[i * 4 + 2] = (byte)(MathX.Clamp(shine) * 225); o[i * 4 + 3] = 255;
            }
            return o;
        }
    }
}
