using System;
using System.Collections.Generic;

namespace Hanuman.Core
{
    // The file formats. Every class here maps one to one onto a JSON file under Resources.
    // Fields are public and names match the JSON keys, because Unity's JsonUtility reads them that way.

    /// <summary>Sheets/*.json: where each picture sits in a PNG, and which pictures make an animation.</summary>
    [Serializable] public class SheetData
    {
        public string name; public bool lit = true; public int width, height;
        public List<FrameData> frames = new List<FrameData>(); public List<ClipData> clips = new List<ClipData>();
        [NonSerialized] Dictionary<string, FrameData> frameMap; [NonSerialized] Dictionary<string, ClipData> clipMap;

        public FrameData Frame(string id)
        {
            if (id == null) return null;
            if (frameMap == null) { frameMap = new Dictionary<string, FrameData>(); foreach (var f in frames) frameMap[f.name] = f; }
            return frameMap.TryGetValue(id, out var r) ? r : null;
        }
        public ClipData Clip(string id)
        {
            if (id == null) return null;
            if (clipMap == null) { clipMap = new Dictionary<string, ClipData>(); foreach (var c in clips) clipMap[c.name] = c; }
            return clipMap.TryGetValue(id, out var r) ? r : null;
        }
        /// <summary>The picture of a clip at a time, or the frame with that name if there is no such clip.</summary>
        public FrameData At(string id, float time)
        {
            var c = Clip(id); if (c == null || c.frames.Count == 0) return Frame(id);
            int i = MathX.Floor(Math.Max(0, time) * c.fps); return Frame(c.frames[c.loop ? i % c.frames.Count : Math.Min(i, c.frames.Count - 1)]);
        }
        /// <summary>The picture of a clip at a step number, for animation driven by distance rather than time.</summary>
        public FrameData Step(string id, int i) { var c = Clip(id); return c == null || c.frames.Count == 0 ? Frame(id) : Frame(c.frames[c.loop ? MathX.Mod(i, c.frames.Count) : MathX.Clamp(i, 0, c.frames.Count - 1)]); }
    }
    /// <summary>One picture. ox, oy is the anchor inside it: the point that lands on the object's position.</summary>
    [Serializable] public class FrameData { public string name; public int x, y, w, h, ox, oy; }
    [Serializable] public class ClipData { public string name; public float fps = 8; public bool loop = true; public List<string> frames = new List<string>(); }

    /// <summary>Levels/*.json: a map drawn in text plus a list of things placed on it.</summary>
    [Serializable] public class LevelData
    {
        public string id, title, tileset = "shrine_tiles";
        public float spawnX, spawnY;
        public List<string> intro = new List<string>();
        public BackdropData backdrop = new BackdropData();
        public List<string> tiles = new List<string>();
        public List<string> back = new List<string>();
        public List<EntityData> entities = new List<EntityData>();
    }
    [Serializable] public class BackdropData
    {
        public string sky = "sky_dawn"; public bool sun = true;
        public List<ParallaxData> layers = new List<ParallaxData>();
        // Sun position and size at the left and right ends of the level.
        public float sunX0 = 520, sunY0 = 262, sunR0 = 26, sunX1 = 470, sunY1 = 118, sunR1 = 50;
    }
    [Serializable] public class ParallaxData { public string image; public float depth, y, drift; }
    /// <summary>A thing in a level. x, y is the map cell it stands in; the other fields mean what its type says they mean.</summary>
    [Serializable] public class EntityData
    {
        public string type, id, sprite, needs, text;
        public float x, y, a, b; public int w, h;
    }

    /// <summary>Foes/*.json: a creature. Pick a behaviour and tune it; no code is needed.</summary>
    [Serializable] public class FoeData
    {
        public string id, sheet, behaviour = "patroller";
        public int hp = 1, treasure = 1; public bool steals;
        public float walkSpeed = 30, attackSpeed = 120, sight = 190, warnTime = .5f, attackTime = 1.6f, restTime = 1.5f;
        // Boxes are half sizes around a centre that sits centerY pixels from the anchor (negative is up).
        public float centerY = -18, hitW = 24, hitH = 24, touchW = 24, touchH = 32;
        public string walkClip = "walk", attackClip = "walk", warnSound = "snort", projectile = "fire";
        public float projectileSpeed = 150;
    }

    /// <summary>Config/hero.json: how Hanuman moves and throws, in pixels and seconds.</summary>
    [Serializable] public class HeroData
    {
        public string sheet = "hero"; public int strength = 6, maxStones = 3;
        public float runSpeed = 112, groundAccel = 900, airAccel = 420, jumpSpeed = 345, gravity = 800, shortHop = 900, maxFall = 420, climbSpeed = 78;
        public float throwSpeed = 290, throwTime = .34f, stoneGravity = 260, coyoteTime = .09f, jumpBuffer = .12f, safeTime = 1.2f;
    }

    /// <summary>Chapters/*.json: the running order. Files play in name order.</summary>
    [Serializable] public class ChapterData { public string id, title; public List<StageData> stages = new List<StageData>(); }
    [Serializable] public class StageData
    {
        public string type, id, music, level, text;
        public List<string> lines = new List<string>();
        public float length = 50, difficulty = 1;
    }

    /// <summary>Everything the game knows, filled by whoever can read files.</summary>
    public sealed class ContentDb
    {
        public readonly Dictionary<string, SheetData> Sheets = new Dictionary<string, SheetData>();
        public readonly Dictionary<string, LevelData> Levels = new Dictionary<string, LevelData>();
        public readonly Dictionary<string, FoeData> Foes = new Dictionary<string, FoeData>();
        public readonly List<ChapterData> Chapters = new List<ChapterData>();
        public HeroData Hero = new HeroData();

        public SheetData Sheet(string id) => Sheets.TryGetValue(id ?? "", out var s) ? s : throw new ContentException($"No sheet called '{id}'. Put {id}.png and {id}.json in Resources/Sheets.");
        public LevelData Level(string id) => Levels.TryGetValue(id ?? "", out var s) ? s : throw new ContentException($"No level called '{id}'. Put {id}.json in Resources/Levels.");
        /// <summary>A backdrop is a sheet with a single picture, registered as "@name".</summary>
        public void AddBackdrop(string name, int w, int h, bool lit) => Sheets["@" + name] = new SheetData { name = "@" + name, lit = lit, width = w, height = h, frames = { new FrameData { name = "all", w = w, h = h } } };
    }
    public sealed class ContentException : Exception { public ContentException(string m) : base(m) { } }
}
