using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hanuman.Core;

namespace Hanuman.Tests
{
    /// <summary>Reads the real content files from disk, both inside Unity and from "dotnet test". Extra adds files that exist only in a test.</summary>
    public sealed class TestContent : IContentSource
    {
        /// <summary>Path under Resources with ending, and the text. For a .png the text is its size, such as 256x96.</summary>
        public readonly Dictionary<string, string> Extra = new Dictionary<string, string>();
        public static ContentDb Load(string look = null) => ContentBuilder.Build(new TestContent(), look);
        static string root; static string Root => root ?? (root = Find());
        static string Find()
        {
            var d = new DirectoryInfo(Directory.GetCurrentDirectory()); while (d != null) { string p = Path.Combine(d.FullName, "Assets", "Hanuman", "Resources"); if (Directory.Exists(p)) return p; d = d.Parent; }
            throw new DirectoryNotFoundException("Assets/Hanuman/Resources");
        }
#if UNITY_5_3_OR_NEWER
        public T Parse<T>(string json) => UnityEngine.JsonUtility.FromJson<T>(json);
        public static string Write(object o) => UnityEngine.JsonUtility.ToJson(o);
#else
        static readonly System.Text.Json.JsonSerializerOptions Options = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        public T Parse<T>(string json) => System.Text.Json.JsonSerializer.Deserialize<T>(json, Options);
        public static string Write(object o) => System.Text.Json.JsonSerializer.Serialize(o, o.GetType(), Options);
#endif
        static string[] Files(string folder, params string[] ends) { string dir = Path.Combine(Root, folder); return Directory.Exists(dir) ? Directory.GetFiles(dir).Where(f => ends.Any(f.EndsWith)).OrderBy(f => f, System.StringComparer.Ordinal).ToArray() : new string[0]; }
        static string Name(string file) => Path.GetFileNameWithoutExtension(file);
        IEnumerable<KeyValuePair<string, string>> Added(string folder, string end) => Extra.Where(e => Path.GetDirectoryName(e.Key).Replace('\\', '/') == folder && e.Key.EndsWith(end)).Select(e => new KeyValuePair<string, string>(Name(e.Key), e.Value));

        public IEnumerable<KeyValuePair<string, string>> Texts(string folder) { var d = new SortedDictionary<string, string>(System.StringComparer.Ordinal); foreach (var f in Files(folder, ".json")) d[Name(f)] = File.ReadAllText(f); foreach (var e in Added(folder, ".json")) d[e.Key] = e.Value; return d; }
        public IEnumerable<PictureFile> Pictures(string folder)
        {
            foreach (var f in Files(folder, ".png")) { var b = new byte[24]; using (var s = File.OpenRead(f)) s.Read(b, 0, 24); yield return new PictureFile { Name = Name(f), Width = b[18] << 8 | b[19], Height = b[22] << 8 | b[23] }; }
            foreach (var e in Added(folder, ".png")) { var size = e.Value.Split('x'); yield return new PictureFile { Name = e.Key, Width = int.Parse(size[0]), Height = int.Parse(size[1]) }; }
        }
        public IEnumerable<string> Sounds(string folder) => Files(folder, ".wav", ".ogg").Select(Name);
    }
}
