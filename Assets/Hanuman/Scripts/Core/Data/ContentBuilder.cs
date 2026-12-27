using System;
using System.Collections.Generic;
using System.Linq;

namespace Hanuman.Core
{
    /// <summary>
    /// Where content files come from. The game reads Unity's Resources and the tests read the disk; a download or a mod folder needs only another one of these.
    /// Folders are relative, such as "Sheets" or "Packs/classic/Sheets". A folder that does not exist simply gives nothing.
    /// </summary>
    public interface IContentSource
    {
        /// <summary>The .json files of a folder: name without ending, and text.</summary>
        IEnumerable<KeyValuePair<string, string>> Texts(string folder);
        IEnumerable<PictureFile> Pictures(string folder);
        /// <summary>Names of the sound files of a folder.</summary>
        IEnumerable<string> Sounds(string folder);
        T Parse<T>(string json);
    }
    /// <summary>A PNG file. HasInk tells whether anything is painted inside x, y, w, h; leave it empty if the pixels are not at hand.</summary>
    public struct PictureFile { public string Name; public int Width, Height; public Func<int, int, int, int, bool> HasInk; }

    /// <summary>
    /// Puts all content together: first the base files, then each art pack of the look on top, then the swaps.
    /// A file in a pack replaces the base file of the same name in the same folder. Packs can hold every kind of file, not just pictures.
    /// </summary>
    public sealed class ContentBuilder
    {
        readonly IContentSource source; readonly ContentDb db = new ContentDb(); readonly SortedDictionary<string, ChapterData> chapters = new SortedDictionary<string, ChapterData>(StringComparer.Ordinal);
        ContentBuilder(IContentSource s) { source = s; }

        /// <summary>look: the name of a look in Config/game.json, or empty for the one chosen there. swaps: false shows everything as it is before swapping, for tools.</summary>
        public static ContentDb Build(IContentSource source, string look = null, bool swaps = true)
        {
            var b = new ContentBuilder(source); var db = b.db; foreach (var t in source.Texts("Config")) if (t.Key == "game") db.Game = b.Read<GameData>(t);
            db.Look = db.Game.Look(look); b.Layer(""); foreach (var p in db.Look.packs) b.Layer("Packs/" + p + "/"); db.Chapters.AddRange(b.chapters.Values); if (swaps) b.Swaps(db.Game.swaps.Concat(db.Look.swaps).ToList()); return db;
        }

        void Layer(string root)
        {
            int found = 0; IEnumerable<KeyValuePair<string, string>> Texts(string folder) { foreach (var t in source.Texts(root + folder)) { found++; yield return t; } }
            foreach (var t in Texts("Sheets")) { var s = Read<SheetData>(t); if (string.IsNullOrEmpty(s.name)) s.name = t.Key; db.Sheets[s.name] = s; db.Normals.Remove(s.name); }
            found += Pictures(root + "Sheets", ""); found += Pictures(root + "Backdrops", "@");
            foreach (var t in Texts("Levels")) { var l = Read<LevelData>(t); db.Levels[l.id] = l; } foreach (var t in Texts("Foes")) { var f = Read<FoeData>(t); db.Foes[f.id] = f; }
            foreach (var t in Texts("Heroes")) db.Heroes[t.Key] = Read<HeroData>(t);
            foreach (var t in Texts("Chapters")) chapters[t.Key] = Read<ChapterData>(t); foreach (var t in Texts("Config")) if (t.Key == "hero") db.Hero = Read<HeroData>(t); else if (t.Key == "menu") db.Menu = Read<MenuData>(t); else if (t.Key == "powers") db.Powers = Read<PowersData>(t); else if (t.Key == "help") db.Help = Read<HelpData>(t);
            foreach (var n in source.Sounds(root + "Audio/Sfx")) { db.Sfx[n] = root + "Audio/Sfx/" + n; found++; } foreach (var n in source.Sounds(root + "Audio/Music")) { db.Music[n] = root + "Audio/Music/" + n; found++; }
            if (found == 0 && root != "") db.Problems.Add($"Look {db.Look.name}: the art pack folder {root.TrimEnd('/')} is missing or empty");
        }

        int Pictures(string folder, string prefix)
        {
            var files = source.Pictures(folder).ToList(); var sizes = new Dictionary<string, BackdropFile>(); if (prefix == "@") foreach (var t in source.Texts(folder)) sizes[t.Key] = Read<BackdropFile>(t); bool Normal(PictureFile p) => p.Name.EndsWith("_n");
            foreach (var p in files.Where(p => !Normal(p)))
            {
                string name = p.Name; int scale = sizes.TryGetValue(name, out var size) ? size.scale : 1;
                if (prefix == "@") { int at = name.LastIndexOf('@'); if (at > 0) { if (!int.TryParse(name.Substring(at + 1), out scale) || scale < 1) throw new ContentException($"{name}: write how fine a backdrop is as name@2"); name = name.Substring(0, at); } bool same = db.Sheets.TryGetValue("@" + name, out var old) && old.width * p.Height == old.height * p.Width; db.AddBackdrop(name, p.Width, p.Height, true, scale); if (!same) db.Normals.Remove("@" + name); }
                else if (name.IndexOf('@') > 0) { var s = ArtTools.Grid(name, p.Width, p.Height, p.HasInk); db.Sheets[s.name] = s; db.Normals.Remove(s.name); name = s.name; }
                else if (db.Sheets.TryGetValue(name, out var s) && s.width * p.Height != s.height * p.Width) db.Problems.Add($"Picture {folder}/{name} is {p.Width} x {p.Height}, but its sheet file is made for {s.width} x {s.height}");
                db.Pictures[prefix + name] = folder + "/" + p.Name;
            }
            foreach (var p in files.Where(Normal)) { string name = p.Name.Substring(0, p.Name.Length - 2); int at = name.LastIndexOf('@'); if (at > 0) name = name.Substring(0, at); db.Normals[prefix + name] = folder + "/" + p.Name; }
            if (prefix == "@") foreach (var s in db.Sheets.Values) if (s.name[0] == '@') s.lit = db.Normals.ContainsKey(s.name); return files.Count;
        }

        // Every swap looks at how things were before any swap, so two things can trade places.
        void Swaps(List<SwapData> list)
        {
            var sheets = new Dictionary<string, SheetData>(db.Sheets); var todo = new List<Action>();
            void Trade<T>(SwapData s, Dictionary<string, T> all, string mark = "")
            {
                if (!all.ContainsKey(mark + s.from)) db.Problems.Add($"Swap: there is no {s.kind} called '{s.from}'"); else if (!all.TryGetValue(mark + s.to, out var with)) db.Problems.Add($"Swap: there is no {s.kind} called '{s.to}' to use instead of '{s.from}'"); else todo.Add(() => all[mark + s.from] = with);
            }
            foreach (var s in list) switch (s.kind)
            {
                case "sheet": Trade(s, db.Sheets); if (sheets.TryGetValue(s.from ?? "", out var a) && sheets.TryGetValue(s.to ?? "", out var b)) { var gone = a.clips.Where(c => b.At(c.name, 0) == null).Select(c => c.name).ToList(); if (gone.Count > 0) db.Problems.Add($"Swap: sheet {s.to} has no {string.Join(", ", gone)}, which {s.from} has, so nothing will show for it"); } break;
                case "backdrop": Trade(s, db.Sheets, "@"); break; case "sound": Trade(s, db.Sfx); break; case "music": Trade(s, db.Music); break; case "level": Trade(s, db.Levels); break; case "enemy": Trade(s, db.Foes); break;
                case "picture": Picture(s, sheets, todo); break; default: db.Problems.Add($"Swap: unknown kind '{s.kind}'. Known: sheet, picture, backdrop, sound, music, level, enemy"); break;
            }
            foreach (var t in todo) t();
        }
        void Picture(SwapData s, Dictionary<string, SheetData> sheets, List<Action> todo)
        {
            bool Split(string path, out SheetData sheet, out string name) { int i = (path ?? "").IndexOf('/'); name = i < 0 ? "" : path.Substring(i + 1); sheet = null; return i > 0 && sheets.TryGetValue(path.Substring(0, i), out sheet) && (sheet.Clip(name) != null || sheet.Frame(name) != null); }
            if (!Split(s.from, out var a, out var from)) { db.Problems.Add($"Swap: there is no picture '{s.from}'. Write it as sheet/name"); return; } if (!Split(s.to, out var b, out var to)) { db.Problems.Add($"Swap: there is no picture '{s.to}'. Write it as sheet/name"); return; }
            var clip = b.Clip(to); var still = b.Frame(to) ?? b.At(to, 0);
            if (a.Clip(from) != null) { if (clip == null) { clip = new ClipData { name = to, frames = { to } }; clip.SetHome(b); } todo.Add(() => a.Swap(from, clip)); } if (a.Frame(from) != null) todo.Add(() => a.Swap(from, still));
        }
        T Read<T>(KeyValuePair<string, string> file) { try { return source.Parse<T>(file.Value); } catch (Exception e) { throw new ContentException($"{file.Key}.json is not valid JSON: {e.Message}"); } }
    }
}
