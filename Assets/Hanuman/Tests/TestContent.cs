using System.IO;
using Hanuman.Core;

namespace Hanuman.Tests
{
    /// <summary>Reads the real content files from disk, both inside Unity and from "dotnet test".</summary>
    public static class TestContent
    {
        static string Root()
        {
            var d = new DirectoryInfo(Directory.GetCurrentDirectory()); while (d != null) { string p = Path.Combine(d.FullName, "Assets", "Hanuman", "Resources"); if (Directory.Exists(p)) return p; d = d.Parent; }
            throw new DirectoryNotFoundException("Assets/Hanuman/Resources");
        }
#if UNITY_5_3_OR_NEWER
        static T Read<T>(string f) => UnityEngine.JsonUtility.FromJson<T>(File.ReadAllText(f));
#else
        static readonly System.Text.Json.JsonSerializerOptions Options = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        static T Read<T>(string f) => System.Text.Json.JsonSerializer.Deserialize<T>(File.ReadAllText(f), Options);
#endif
        static string[] Files(string dir, string what) { var a = Directory.GetFiles(Path.Combine(Root(), dir), what); System.Array.Sort(a, string.CompareOrdinal); return a; }

        public static ContentDb Load()
        {
            var db = new ContentDb(); foreach (var f in Files("Sheets", "*.json")) { var s = Read<SheetData>(f); db.Sheets[s.name] = s; } foreach (var f in Files("Levels", "*.json")) { var l = Read<LevelData>(f); db.Levels[l.id] = l; }
            foreach (var f in Files("Sheets", "*@*.png")) { var b = File.ReadAllBytes(f); var s = ArtTools.Grid(Path.GetFileNameWithoutExtension(f), b[18] << 8 | b[19], b[22] << 8 | b[23]); db.Sheets[s.name] = s; }
            foreach (var f in Files("Foes", "*.json")) { var e = Read<FoeData>(f); db.Foes[e.id] = e; } foreach (var f in Files("Chapters", "*.json")) db.Chapters.Add(Read<ChapterData>(f)); db.Hero = Read<HeroData>(Path.Combine(Root(), "Config", "hero.json"));
            foreach (var f in Files("Backdrops", "*.png")) { string n = Path.GetFileNameWithoutExtension(f); if (n.EndsWith("_n")) continue; var b = File.ReadAllBytes(f); db.AddBackdrop(n, b[18] << 8 | b[19], b[22] << 8 | b[23], File.Exists(f.Replace(".png", "_n.png"))); }
            return db;
        }
    }
}
