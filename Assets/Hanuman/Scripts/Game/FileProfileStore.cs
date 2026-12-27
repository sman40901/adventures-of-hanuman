using System;
using System.Collections.Generic;
using System.IO;
using Hanuman.Core;
using UnityEngine;

namespace Hanuman.Game
{
    /// <summary>Keeps each player in a file of their own, in the folder "Profiles" where Unity keeps data of this game.</summary>
    public sealed class FileProfileStore : IProfileStore
    {
        readonly string folder; public FileProfileStore(string path = null) { folder = path ?? Path.Combine(Application.persistentDataPath, "Profiles"); }

        public IEnumerable<ProfileData> All()
        {
            var all = new List<ProfileData>(); if (!Directory.Exists(folder)) return all;
            foreach (var file in Directory.GetFiles(folder, "*.json"))
                // A broken file is left where it is, so that it can still be rescued by hand.
                try { var p = JsonUtility.FromJson<ProfileData>(File.ReadAllText(file)); if (p == null || string.IsNullOrEmpty(p.name)) throw new InvalidDataException("no player name in it"); p.id = Path.GetFileNameWithoutExtension(file); all.Add(p); }
                catch (Exception e) { Debug.LogWarning($"The player file {file} could not be read: {e.Message}"); }
            return all;
        }
        // Written beside the old file first, so that a crash halfway never costs a save.
        public void Write(ProfileData p)
        {
            Directory.CreateDirectory(folder); string file = Path.Combine(folder, p.id + ".json"), fresh = file + ".new"; File.WriteAllText(fresh, JsonUtility.ToJson(p, true));
            if (File.Exists(file)) File.Replace(fresh, file, file + ".bak"); else File.Move(fresh, file);
        }
    }
}
