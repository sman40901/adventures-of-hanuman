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
        /// <summary>How many pixels of the picture make one pixel of the game's 640 x 360 view. 1 is chunky, 2 is fine. All numbers in this file count picture pixels.</summary>
        public int scale = 1;
        public List<FrameData> frames = new List<FrameData>(); public List<ClipData> clips = new List<ClipData>();
        [NonSerialized] Dictionary<string, FrameData> frameMap; [NonSerialized] Dictionary<string, ClipData> clipMap;

        // The maps are filled on first use. Pictures and clips remember the sheet they came from, so a swapped one still finds its file.
        void Index()
        {
            if (frameMap != null) return; frameMap = new Dictionary<string, FrameData>(); clipMap = new Dictionary<string, ClipData>();
            foreach (var f in frames) { f.SetHome(this); frameMap[f.name] = f; } foreach (var c in clips) { c.SetHome(this); clipMap[c.name] = c; }
        }
        public FrameData Frame(string id) { Index(); return id != null && frameMap.TryGetValue(id, out var r) ? r : null; }
        public ClipData Clip(string id) { Index(); return id != null && clipMap.TryGetValue(id, out var r) ? r : null; }
        /// <summary>Makes a name in this sheet show a picture or clip of any sheet.</summary>
        public void Swap(string id, FrameData f) { Index(); frameMap[id] = f; }
        public void Swap(string id, ClipData c) { Index(); clipMap[id] = c; }
        /// <summary>The picture of a clip at a time, or the frame with that name if there is no such clip.</summary>
        public FrameData At(string id, float time)
        {
            var c = Clip(id); if (c == null || c.frames.Count == 0) return Frame(id);
            int i = MathX.Floor(Math.Max(0, time) * c.fps); return c.Picture(this, c.frames[c.loop ? i % c.frames.Count : Math.Min(i, c.frames.Count - 1)]);
        }
        /// <summary>The picture of a clip at a step number, for animation driven by distance rather than time.</summary>
        public FrameData Step(string id, int i) { var c = Clip(id); return c == null || c.frames.Count == 0 ? Frame(id) : c.Picture(this, c.frames[c.loop ? MathX.Mod(i, c.frames.Count) : MathX.Clamp(i, 0, c.frames.Count - 1)]); }
    }
    /// <summary>One picture. ox, oy is the anchor inside it: the point that lands on the object's position.</summary>
    [Serializable] public class FrameData { public string name; public int x, y, w, h, ox, oy; [NonSerialized] SheetData home; internal void SetHome(SheetData s) => home = s; public SheetData Home(SheetData asked) => home ?? asked; }
    [Serializable] public class ClipData { public string name; public float fps = 8; public bool loop = true; public List<string> frames = new List<string>(); [NonSerialized] SheetData home; internal void SetHome(SheetData s) => home = s; public FrameData Picture(SheetData asked, string frame) => (home ?? asked).Frame(frame); }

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
        /// <summary>Air and light: names of Effect classes such as dust, mist, shafts, foreground.</summary>
        public List<string> effects = new List<string>();
        /// <summary>The daylight of this level.</summary>
        public LightData light = new LightData();
        /// <summary>Colours the stone, the ground and the plants of the tileset, so that one tileset serves several places. Can be left out.</summary>
        public float[] tint;
        /// <summary>Said when Hanuman lands on spikes.</summary>
        public string spikeText = "The old spikes are still sharp.";
        /// <summary>Strength lost to spikes and fire mouths.</summary>
        public int hazardDamage = 1;
        /// <summary>How far Hanuman himself lights a dark level. 0 is not at all.</summary>
        public float heroLight;
        /// <summary>Groups of enemies that come one after another once he passes column "waveFrom". When the last one is beaten the signal "waves" is given, for a barrier or an exit that "needs" it.</summary>
        public List<WaveData> waves = new List<WaveData>(); public float waveFrom;
        /// <summary>The way through the level, place by place. Vayu shows it to a player who is stuck, and the tests walk it.</summary>
        public List<WayData> way = new List<WayData>();
    }
    /// <summary>A place on the way: column x, and the row of the floor under it. how: empty to walk or jump there, "up" or "down" a ladder, "lever", "crawl" as small as a cat, or "fight" until the exit is free. hint: what Vayu says to someone stuck before it.</summary>
    [Serializable] public class WayData { public float x, row; public string how, hint; }
    /// <summary>One group of enemies. "text" is said as it comes.</summary>
    [Serializable] public class WaveData { public string text, music; public List<EntityData> foes = new List<EntityData>(); }
    /// <summary>Daylight as red, green, blue from 0 to about 1. ambient comes from everywhere, key from the low sun. The second pair is for places with a back wall.</summary>
    [Serializable] public class LightData { public float[] ambient = { .62f, .52f, .62f }, key = { .72f, .46f, .3f }, ambientInside = { .36f, .35f, .5f }, keyInside = { .1f, .07f, .1f }; }
    [Serializable] public class BackdropData
    {
        public string sky = "sky_dawn"; public bool sun = true;
        public List<ParallaxData> layers = new List<ParallaxData>();
        // Sun position and size at the left and right ends of the level.
        public float sunX0 = 520, sunY0 = 262, sunR0 = 26, sunX1 = 470, sunY1 = 118, sunR1 = 50;
    }
    /// <summary>Backdrops/*.json, only needed for fine art: how many picture pixels make one game pixel. The name sky@2.png says the same.</summary>
    [Serializable] public class BackdropFile { public int scale = 1; }
    [Serializable] public class ParallaxData { public string image; public float depth, y, drift; /* 0 as painted, up to 1 black: keeps a bright backdrop behind the people */ public float dark; }
    /// <summary>A thing in a level. x, y is the map cell it stands in; the other fields mean what its type says they mean.</summary>
    [Serializable] public class EntityData
    {
        public string type, id, sprite, needs, text;
        /// <summary>Said when it is over: a boss beaten, the last thing of a group broken or lit.</summary>
        public string after;
        public float x, y, a, b; public int w, h;
    }

    /// <summary>Foes/*.json: a creature. Pick a behaviour and tune it; no code is needed.</summary>
    [Serializable] public class FoeData
    {
        public string id, sheet, behaviour = "patroller";
        /// <summary>hp: how much harm it can take. damage: how much strength its touch or shot costs Hanuman.</summary>
        public int hp = 1, damage = 1, treasure = 1; public bool steals;
        public float walkSpeed = 30, attackSpeed = 120, sight = 190, warnTime = .5f, attackTime = 1.6f, restTime = 1.5f;
        // Boxes are half sizes around a centre that sits centerY pixels from the anchor (negative is up).
        public float centerY = -18, hitW = 24, hitH = 24, touchW = 24, touchH = 32;
        public string walkClip = "walk", attackClip = "walk", warnSound = "snort", projectile = "fire";
        public float projectileSpeed = 150;
        /// <summary>For champions: arrows in one volley (0 throws none), how far apart they fan out, and whether it leaps.</summary>
        public int shots; public float fan = .22f; public bool leaps;
        /// <summary>boss: shows its strength in the panel. overlooks: does not notice Hanuman while he is small. downClip: a picture it keeps when beaten, instead of falling away.</summary>
        public bool boss, overlooks; public string downClip;
        /// <summary>Drawn larger or smaller, and coloured, so that one sheet serves several enemies.</summary>
        public float size = 1; public float[] tint = { 1, 1, 1 };
    }

    /// <summary>Config/hero.json and Heroes/*.json: how Hanuman moves and throws, in pixels and seconds. A chapter or a stage names the one it wants under "hero"; without a name it is Config/hero.json.</summary>
    [Serializable] public class HeroData
    {
        public string sheet = "hero"; public int strength = 6, damage = 1, maxStones = 3;
        public float runSpeed = 112, groundAccel = 900, airAccel = 420, jumpSpeed = 345, gravity = 800, shortHop = 900, maxFall = 420, climbSpeed = 78;
        public float throwSpeed = 290, throwTime = .34f, stoneGravity = 260, coyoteTime = .09f, jumpBuffer = .12f, safeTime = 1.2f;
        /// <summary>shrinks: DOWN makes him as small as a cat. rider: a picture, written sheet/name, that sits on his shoulders and shoots for him. shot: "stone" or "arrow". burning: his tail is on fire.</summary>
        public float tall = 56, halfWidth = 9; // his body, for walls, ceilings and blows; hair, tail and arms do not count
        public bool shrinks, burning; public string rider, shot = "stone"; public float riderX, riderY = -46;
    }

    /// <summary>Chapters/*.json: the running order. Files play in name order.</summary>
    [Serializable] public class ChapterData { public string id, title, hero; public List<StageData> stages = new List<StageData>(); }
    [Serializable] public class StageData
    {
        public string type, id, music, level, text, hero;
        public List<string> lines = new List<string>(), effects = new List<string>();
        /// <summary>What Vayu says to a player who is stuck here: first a hint, then exactly what to do.</summary>
        public List<string> hints = new List<string>();
        /// <summary>For stages without a level: another sky and other backdrop layers than the stage's own. For flights: who waits at the end.</summary>
        public string sky, boss = "rahu"; public List<ParallaxData> layers = new List<ParallaxData>();
        public float length = 50, difficulty = 1;
        /// <summary>For flights. sun: whether he flies at the sun, with its heat, or through a storm. ahead: a picture, written sheet/name, that flees in front of him.</summary>
        public bool sun = true; public string ahead;
        /// <summary>How many things a "stillness" stage asks for before it goes on.</summary>
        public int goal = 16;
        /// <summary>Strength lost to anything that hits him in a flight, and the name shown for a saved game.</summary>
        public int damage = 1; public string title;
        /// <summary>For flights. hazards: what comes at him ("fire", "spark", "storm", "arrow", "orb"); empty is the usual mix. carry: a picture he holds over his head. night: moonlight.</summary>
        public List<string> hazards = new List<string>(); public string carry; public bool night;
        /// <summary>For "stillness": true gives the breath back instead of taking it.</summary>
        public bool wake;
        /// <summary>For "scene": who stands where, what happens at which line, and the ground and light.</summary>
        public List<ActorData> actors = new List<ActorData>(); public List<CueData> cues = new List<CueData>(); public string ground; public float groundY = 268; public float[] ambient, key;
        /// <summary>For "gifts": the gods in order.</summary>
        public List<GiftData> gifts = new List<GiftData>();
    }
    /// <summary>Someone or something in a scene. sheet "hero" is Hanuman as he is now. It is there from line "from" to line "until" (-1 is to the end) and walks from x, y to toX, toY if they are given.</summary>
    [Serializable] public class ActorData { public string sheet, image, glow; public float x, y = 268, toX = -1, toY = -1, size = 1, time = 1.6f, sway; public int from, until = -1; public bool flip; public float[] tint; }
    /// <summary>What happens as a line of a scene begins.</summary>
    [Serializable] public class CueData { public int line; public string sound, music; public float flash, shake; }
    /// <summary>A god's gift: his power rains down until the child has the gift, then it cannot hurt him any more.</summary>
    [Serializable] public class GiftData { public string text, after, hazard = "spark", colour = "ffd040"; public float time = 7; }

    /// <summary>Config/game.json: which looks exist, which one is on, and what is swapped for what.</summary>
    [Serializable] public class GameData
    {
        public string look = "new", panel = "stone";
        public List<LookData> looks = new List<LookData>(); public List<SwapData> swaps = new List<SwapData>();
        public LookData Look(string name) => looks.Find(l => l.name == name) ?? looks.Find(l => l.name == look) ?? (looks.Count > 0 ? looks[0] : new LookData());
    }
    /// <summary>One complete look of the game: art packs laid over the base files, and how finely the picture is drawn.</summary>
    [Serializable] public class LookData
    {
        public string name = "base", panel; public List<string> packs = new List<string>(); public List<SwapData> swaps = new List<SwapData>();
        /// <summary>pixels: drawn pixels per game pixel. colours: steps per colour channel. rim: strength of the light around outlines.</summary>
        public int pixels = 2, colours = 48; public float rim = 1;
        /// <summary>Whether dust, mist and the other effects are shown.</summary>
        public bool effects = true;
    }
    /// <summary>Wherever the game asks for "from", it gets "to". kind is sheet, picture, backdrop, sound, music, level or enemy. A picture is written sheet/name and may also be a clip.</summary>
    [Serializable] public class SwapData { public string kind = "sheet", from, to; }

    /// <summary>Everything the game knows, filled by ContentBuilder.</summary>
    public sealed class ContentDb
    {
        public readonly Dictionary<string, SheetData> Sheets = new Dictionary<string, SheetData>();
        public readonly Dictionary<string, LevelData> Levels = new Dictionary<string, LevelData>();
        public readonly Dictionary<string, FoeData> Foes = new Dictionary<string, FoeData>();
        public readonly List<ChapterData> Chapters = new List<ChapterData>();
        public HeroData Hero = new HeroData(); public readonly Dictionary<string, HeroData> Heroes = new Dictionary<string, HeroData>();
        /// <summary>Hanuman as a chapter or stage names him, or the usual one.</summary>
        public HeroData HeroOf(string id) => string.IsNullOrEmpty(id) ? Hero : Heroes.TryGetValue(id, out var h) ? h : throw new ContentException($"No hero called '{id}'. Put {id}.json in Resources/Heroes.");
        public GameData Game = new GameData(); public LookData Look = new LookData(); public MenuData Menu = new MenuData(); public PowersData Powers = new PowersData(); public HelpData Help = new HelpData();
        /// <summary>Which file each name leads to after packs and swaps. Whoever draws and plays sound looks files up here.</summary>
        public readonly Dictionary<string, string> Pictures = new Dictionary<string, string>(), Normals = new Dictionary<string, string>(), Sfx = new Dictionary<string, string>(), Music = new Dictionary<string, string>();
        /// <summary>Mistakes found while putting packs and swaps together.</summary>
        public readonly List<string> Problems = new List<string>();
        public string PanelName => !string.IsNullOrEmpty(Look.panel) ? Look.panel : Game.panel;

        public SheetData Sheet(string id) => Sheets.TryGetValue(id ?? "", out var s) ? s : throw new ContentException($"No sheet called '{id}'. Put {id}.png and {id}.json in Resources/Sheets.");
        public LevelData Level(string id) => Levels.TryGetValue(id ?? "", out var s) ? s : throw new ContentException($"No level called '{id}'. Put {id}.json in Resources/Levels.");
        /// <summary>A picture written as sheet/name, or null.</summary>
        public FrameData Picture(string path) { int cut = path == null ? -1 : path.IndexOf('/'); return cut > 0 && Sheets.TryGetValue(path.Substring(0, cut), out var s) ? s.Frame(path.Substring(cut + 1)) : null; }
        /// <summary>A backdrop is a sheet with a single picture, registered as "@name".</summary>
        public void AddBackdrop(string name, int w, int h, bool lit, int scale = 1) => Sheets["@" + name] = new SheetData { name = "@" + name, lit = lit, width = w, height = h, scale = scale, frames = { new FrameData { name = "all", w = w, h = h } } };
    }
    public sealed class ContentException : Exception { public ContentException(string m) : base(m) { } }
}
