using System.Collections.Generic;
using Hanuman.Core;
using UnityEngine;

namespace Hanuman.Game
{
    /// <summary>
    /// Reads content files from Unity's Resources folders and keeps the pictures and sounds. ContentBuilder decides which file wins.
    /// To load from somewhere else later (Addressables, downloads, mods), write another IContentSource and change only this class.
    /// </summary>
    public sealed class ContentLoader : IContentSource
    {
        public ContentDb Db { get; private set; }
        readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>(); readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();

        /// <summary>look: a look from Config/game.json, or empty for the one chosen there.</summary>
        public static ContentLoader Load(string look = null, bool swaps = true) { var c = new ContentLoader(); c.Db = ContentBuilder.Build(c, look, swaps); return c; }

        public Texture2D Picture(string sheet) => Find(Db.Pictures, pictures, sheet);
        public Texture2D Normal(string sheet) => Find(Db.Normals, pictures, sheet);
        public AudioClip Sfx(string id) => Find(Db.Sfx, sounds, id);
        public AudioClip Music(string id) => Find(Db.Music, sounds, id);
        static T Find<T>(Dictionary<string, string> names, Dictionary<string, T> files, string id) where T : Object => id != null && names.TryGetValue(id, out var path) && files.TryGetValue(path, out var f) ? f : null;

        IEnumerable<KeyValuePair<string, string>> IContentSource.Texts(string folder) { var all = Resources.LoadAll<TextAsset>(folder); System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name)); foreach (var t in all) yield return new KeyValuePair<string, string>(t.name, t.text); }
        IEnumerable<PictureFile> IContentSource.Pictures(string folder)
        {
            foreach (var t in Resources.LoadAll<Texture2D>(folder)) { pictures[folder + "/" + t.name] = t; Color32[] px = null; int w = t.width, h = t.height; var f = new PictureFile { Name = t.name, Width = w, Height = h }; if (t.isReadable && t.name.IndexOf('@') > 0) f.HasInk = (x, y, cw, ch) => { px = px ?? t.GetPixels32(); for (int j = y; j < y + ch; j++) for (int i = x; i < x + cw; i++) if (px[(h - 1 - j) * w + i].a > 0) return true; return false; }; yield return f; }
        }
        IEnumerable<string> IContentSource.Sounds(string folder) { foreach (var a in Resources.LoadAll<AudioClip>(folder)) { sounds[folder + "/" + a.name] = a; yield return a.name; } }
        T IContentSource.Parse<T>(string json) => JsonUtility.FromJson<T>(json);
    }
}
