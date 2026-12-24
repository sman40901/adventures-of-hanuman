using System.Collections.Generic;
using Hanuman.Core;
using UnityEngine;

namespace Hanuman.Game
{
    /// <summary>
    /// Finds every content file by its folder and hands it to the engine. Nothing is listed by hand, so dropping a file in is enough.
    /// To load content from somewhere else later (Addressables, downloads, mods), replace this class only.
    /// </summary>
    public sealed class ContentLoader
    {
        public readonly ContentDb Db = new ContentDb();
        public readonly Dictionary<string, Texture2D> Colour = new Dictionary<string, Texture2D>(), Normal = new Dictionary<string, Texture2D>();
        public readonly Dictionary<string, AudioClip> Sfx = new Dictionary<string, AudioClip>(), Music = new Dictionary<string, AudioClip>();

        public static ContentLoader Load()
        {
            var c = new ContentLoader(); var db = c.Db;
            foreach (var t in Resources.LoadAll<TextAsset>("Sheets")) { var s = Read<SheetData>(t); db.Sheets[s.name] = s; }
            c.Textures("Sheets", ""); c.Textures("Backdrops", "@"); foreach (var name in new List<string>(c.Colour.Keys)) if (name[0] == '@') { var t = c.Colour[name]; db.AddBackdrop(name.Substring(1), t.width, t.height, c.Normal.ContainsKey(name)); }
            foreach (var t in Resources.LoadAll<TextAsset>("Levels")) { var l = Read<LevelData>(t); db.Levels[l.id] = l; }
            foreach (var t in Resources.LoadAll<TextAsset>("Foes")) { var f = Read<FoeData>(t); db.Foes[f.id] = f; }
            var chapters = Resources.LoadAll<TextAsset>("Chapters"); System.Array.Sort(chapters, (a, b) => string.CompareOrdinal(a.name, b.name)); foreach (var t in chapters) db.Chapters.Add(Read<ChapterData>(t));
            var hero = Resources.Load<TextAsset>("Config/hero"); if (hero != null) db.Hero = Read<HeroData>(hero);
            foreach (var a in Resources.LoadAll<AudioClip>("Audio/Sfx")) c.Sfx[a.name] = a; foreach (var a in Resources.LoadAll<AudioClip>("Audio/Music")) c.Music[a.name] = a;
            return c;
        }

        void Textures(string folder, string prefix)
        {
            foreach (var t in Resources.LoadAll<Texture2D>(folder))
            {
                string n = t.name; if (n.EndsWith("_n")) { n = n.Substring(0, n.Length - 2); int cut = n.LastIndexOf('@'); Normal[prefix + (cut > 0 ? n.Substring(0, cut) : n)] = t; continue; }
                if (n.IndexOf('@') > 0) { var s = ArtTools.Grid(n, t.width, t.height, Filled(t, n)); Db.Sheets[s.name] = s; n = s.name; }
                Colour[prefix + n] = t;
            }
        }
        // Skips empty cells of a grid sheet, so rows can have different lengths.
        static System.Func<int, int, bool> Filled(Texture2D t, string name)
        {
            if (!t.isReadable) return null; var size = name.Substring(name.LastIndexOf('@') + 1).Split('x'); if (size.Length != 2 || !int.TryParse(size[0], out int w) || !int.TryParse(size[1], out int h)) return null; var px = t.GetPixels32();
            return (c, r) => { for (int y = r * h; y < (r + 1) * h; y++) for (int x = c * w; x < (c + 1) * w; x++) if (px[(t.height - 1 - y) * t.width + x].a > 0) return true; return false; };
        }
        static T Read<T>(TextAsset t) { try { return JsonUtility.FromJson<T>(t.text); } catch (System.Exception e) { throw new ContentException($"{t.name}.json is not valid JSON: {e.Message}"); } }
    }
}
