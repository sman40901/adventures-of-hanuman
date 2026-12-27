using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    // What is written to disk about a player. Public fields only, because Unity's JsonUtility reads them that way.

    /// <summary>One player: a name and the saved games.</summary>
    [Serializable] public class ProfileData
    {
        public int version = 1; public string id = "", name = ""; public string lastPlayed = "";
        public List<SaveData> saves = new List<SaveData>();
        public SaveData Save(int slot) => saves.Find(s => s.slot == slot);
        /// <summary>The save made last, or null.</summary>
        public SaveData Newest { get { SaveData best = null; foreach (var s in saves) if (best == null || string.CompareOrdinal(s.savedAt, best.savedAt) > 0) best = s; return best; } }
    }

    /// <summary>One saved game. Slot 0 is the one the game writes by itself.</summary>
    [Serializable] public class SaveData
    {
        public int slot; public string savedAt = "", place = "";
        // The stage is found by chapter and place in the running order. Type and level let an old save find it after stages were added.
        public string chapter = "", stageType = "", level = ""; public int stage;
        public int strength, gems, food; public float playTime;
        public StageSave state = new StageSave();
    }

    /// <summary>What a stage needs to continue where it was. Each stage fills in what it uses; empty means it starts from its beginning.</summary>
    [Serializable] public class StageSave
    {
        public bool used; public float x, y, progress; public int dir = 1; public string checkpoint = "", leverHint = "";
        /// <summary>Things collected or finished, things switched on, and levers pulled.</summary>
        public List<string> gone = new List<string>(), on = new List<string>(), signals = new List<string>(), bag = new List<string>();
        public List<ItemSave> items = new List<ItemSave>();
    }
    [Serializable] public class ItemSave { public string id, picture; }

    /// <summary>Where profiles are kept. The game uses files on the computer; cloud saves would be another one of these.</summary>
    public interface IProfileStore
    {
        IEnumerable<ProfileData> All();
        void Write(ProfileData profile);
    }
}
