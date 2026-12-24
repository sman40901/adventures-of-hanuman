using System.IO;
using Hanuman.Core;
using UnityEditor;
using UnityEngine;

namespace Hanuman.EditorTools
{
    /// <summary>Reading and writing content files from editor tools.</summary>
    public static class ContentFolder
    {
        public const string Root = "Assets/Hanuman/Resources";
        public static string LevelPath(string id) => $"{Root}/Levels/{id}.json";
        public static void Write(string path, object data) { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, JsonUtility.ToJson(data, true) + "\n"); AssetDatabase.ImportAsset(path); }
        public static T Read<T>(string path) => JsonUtility.FromJson<T>(File.ReadAllText(path));
        /// <summary>Letters, digits and underscores only, so names work in files and in code.</summary>
        public static string CleanId(string s) { var b = new System.Text.StringBuilder(); foreach (char c in (s ?? "").Trim().ToLowerInvariant()) b.Append(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' ? c : '_'); return b.ToString().Trim('_'); }
        /// <summary>The chapter that holds a level, or the last one.</summary>
        public static string LastChapter() { var f = Directory.GetFiles(Root + "/Chapters", "*.json"); System.Array.Sort(f, string.CompareOrdinal); return f.Length == 0 ? null : f[f.Length - 1].Replace('\\', '/'); }
        public static bool AddToChapter(string path, string level)
        {
            var c = Read<ChapterData>(path); if (c.stages.Exists(s => s.type == "platform" && s.level == level)) return false; int at = c.stages.FindLastIndex(s => s.type == "platform" || s.type == "title"); c.stages.Insert(at + 1, new StageData { type = "platform", level = level, music = "shrine" }); Write(path, c); return true;
        }
    }
}
