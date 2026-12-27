using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>The letters used in level maps.</summary>
    public static class Tile
    {
        public const int Size = 32;
        public const char Empty = ' ', Solid = '#', Ladder = 'H', Plank = '=', Spikes = '^', BackWall = '1', BackRock = '2';
        public const string All = " #H=^";
    }

    /// <summary>A level's grid. Rows count down from the top, as in the file.</summary>
    public sealed class TileMap
    {
        public readonly int W, H; readonly char[,] front, back;
        public TileMap(LevelData l)
        {
            H = l.tiles.Count; W = H > 0 ? l.tiles[0].Length : 0; front = new char[W, H]; back = new char[W, H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { front[x, y] = x < l.tiles[y].Length ? l.tiles[y][x] : Tile.Empty; back[x, y] = y < l.back.Count && x < l.back[y].Length ? l.back[y][x] : Tile.Empty; }
        }
        public char At(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? Tile.Empty : front[x, y];
        public char Back(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? Tile.Empty : back[x, y];
        public bool Solid(int x, int y) => x < 0 || x >= W || At(x, y) == Tile.Solid;
        public static int Cell(float p) => MathX.Floor(p / Tile.Size);
        public char AtPixel(float x, float y) => At(Cell(x), Cell(y));
        public bool SolidPixel(float x, float y) => Solid(Cell(x), Cell(y));
    }

    /// <summary>
    /// Dresses a map with pictures from a tileset sheet, so level makers only place letters.
    /// Walls get edges, ledges get stone or grass tops, and rooms get shadows, all from the neighbouring cells.
    /// Any sheet with the same picture names works as a new look; missing pictures are simply skipped.
    /// </summary>
    public sealed class TileSkin
    {
        /// <summary>Colours every picture of the skin.</summary>
        public Vec3 Tint = Vec3.One;
        struct Piece { public FrameData Image; public int X, Y; public float Alpha; }
        readonly SheetData sheet; readonly List<Piece> back = new List<Piece>(), front = new List<Piece>();

        public TileSkin(TileMap m, SheetData skin, IEnumerable<EntityData> decor, System.Func<string, FrameData> picture = null)
        {
            sheet = skin; const int S = Tile.Size;
            for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
            {
                char b = m.Back(x, y); if (b == Tile.Empty || m.Solid(x, y)) continue;
                bool ragged = b == Tile.BackRock && m.Back(x, y - 1) == Tile.Empty && !m.Solid(x, y - 1); Add(back, Patch(b == Tile.BackWall ? "wall" : ragged ? "cavetop" : "cave", x, y), x * S, y * S);
            }
            foreach (var d in decor) Add(back, skin.Frame(d.sprite) ?? picture?.Invoke(d.sprite), MathX.Round(d.x * S), MathX.Round(d.y * S));
            for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
            {
                int X = x * S, Y = y * S;
                if (!m.Solid(x, y)) { if (m.Back(x, y) != Tile.Empty) { if (m.Solid(x, y - 1)) Add(back, skin.Frame("shade_up"), X, Y); if (m.Solid(x - 1, y)) Add(back, skin.Frame("shade_left"), X, Y); if (m.Solid(x + 1, y)) Add(back, skin.Frame("shade_right"), X, Y); } continue; }
                Add(front, Patch("floor", x, y), X, Y); bool up = !m.Solid(x, y - 1), down = y + 1 < m.H && !m.Solid(x, y + 1);
                int deep = 4; for (int i = -3; i <= 3; i++) deep = System.Math.Min(deep, Depth(m, x + i, y)); if (deep > 1) Add(front, skin.Frame("dark"), X, Y, (deep - 1) * .25f); if (deep > 0 && deep < 4) Add(front, skin.Frame("dark_fade"), X, Y, .25f / (1 - System.Math.Max(0, deep - 1) * .25f));
                if (!m.Solid(x - 1, y)) Add(front, skin.Frame("edge_left"), X, Y); if (!m.Solid(x + 1, y)) Add(front, skin.Frame("edge_right"), X, Y); if (down) Add(front, skin.Frame("edge_bottom"), X, Y);
                if (up) { bool open = m.Back(x, y - 1) == Tile.Empty; Add(front, skin.Frame((open ? "top_moss_" : "top_stone_") + MathX.Mod(x, 4)), X, Y); if (open) Add(front, skin.Frame("grass_" + MathX.Mod(x * 5 + y * 3, 8)), X, Y); }
            }
            for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++) { char c = m.At(x, y); if (c == Tile.Ladder || c == Tile.Plank || c == Tile.Spikes) Add(front, c == Tile.Plank ? PlankAt(m, x, y) : skin.Frame(c == Tile.Ladder ? "ladder" : "spikes"), x * S, y * S); }
        }
        // A tileset can have pictures for the two ends of a row of planks.
        FrameData PlankAt(TileMap m, int x, int y) { bool Open(int at) => m.At(at, y) != Tile.Plank && m.At(at, y) != Tile.Ladder; return (Open(x - 1) ? sheet.Frame("plank_left") : Open(x + 1) ? sheet.Frame("plank_right") : null) ?? sheet.Frame("plank"); }
        // Wall textures are 4 x 4 cells so that bricks run across cell borders; a tileset with one plain picture is fine too.
        FrameData Patch(string name, int x, int y) => sheet.Frame(name + "_" + MathX.Mod(x, 4) + MathX.Mod(y, 4)) ?? sheet.Frame(name);
        /// <summary>How many cells of stone lie above this one. Deep stone fades into darkness.</summary>
        static int Depth(TileMap m, int x, int y) { int d = 0; while (d < 4 && m.Solid(x, y - d - 1)) d++; return m.Solid(x, y) ? d : 0; }
        static void Add(List<Piece> to, FrameData f, int x, int y, float alpha = 1) { if (f != null) to.Add(new Piece { Image = f, X = x, Y = y, Alpha = alpha }); }
        void Draw(List<Piece> list, Frame f, int cx, int cy) { foreach (var p in list) { int k = p.Image.Home(sheet).scale, left = p.X - cx - p.Image.ox / k; if (left < Frame.Width + 8 && left + p.Image.w / k > -8) { int n = f.Sprites.Count; f.Sprite(sheet, p.Image, p.X - cx, p.Y - cy, false, p.Alpha); if (f.Sprites.Count > n) f.Dye(Tint); } } }
        public void DrawBack(Frame f, int cx, int cy) => Draw(back, f, cx, cy);
        public void DrawFront(Frame f, int cx, int cy) => Draw(front, f, cx, cy);
    }
}
