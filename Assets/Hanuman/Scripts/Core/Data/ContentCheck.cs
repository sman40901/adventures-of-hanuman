using System.Collections.Generic;

namespace Hanuman.Core
{
    /// <summary>Finds mistakes in content before the game runs. The editor menu, the tests and the game itself all use it.</summary>
    public static class ContentCheck
    {
        public static List<string> Run(ContentDb db)
        {
            var bad = new List<string>(db.Problems); if (!Registry.Panels.Has(db.PanelName)) bad.Add($"Unknown status panel '{db.PanelName}'. Known: {Registry.Panels.Names}");
            foreach (var s in db.Sheets.Values)
            {
                if (s.scale < 1) bad.Add($"Sheet {s.name}: scale must be 1 or more"); if (db.Pictures.Count > 0 && !db.Pictures.ContainsKey(s.name)) bad.Add($"Sheet {s.name} has no picture file");
                foreach (var f in s.frames) if (f.x < 0 || f.y < 0 || f.w <= 0 || f.h <= 0 || f.x + f.w > s.width || f.y + f.h > s.height) bad.Add($"Sheet {s.name}: frame {f.name} lies outside the picture");
                foreach (var c in s.clips) { if (c.frames.Count == 0) bad.Add($"Sheet {s.name}: clip {c.name} is empty"); foreach (var f in c.frames) if (s.Frame(f) == null) bad.Add($"Sheet {s.name}: clip {c.name} uses missing frame {f}"); }
            }
            foreach (var f in db.Foes.Values)
            {
                if (!Registry.Behaviours.Has(f.behaviour)) bad.Add($"Foe {f.id}: unknown behaviour '{f.behaviour}'. Known: {Registry.Behaviours.Names}");
                if (!db.Sheets.TryGetValue(f.sheet ?? "", out var s)) { bad.Add($"Foe {f.id}: missing sheet '{f.sheet}'"); continue; }
                foreach (var c in new[] { f.walkClip, f.attackClip }) if (s.At(c, 0) == null) bad.Add($"Foe {f.id}: sheet {f.sheet} has no clip or frame '{c}'");
            }
            if (db.Heroes.Count > 0) foreach (var h in db.Heroes)
            {
                if (!db.Sheets.TryGetValue(h.Value.sheet ?? "", out var s)) { bad.Add($"Hero {h.Key}: missing sheet '{h.Value.sheet}'"); continue; }
                foreach (var c in new[] { "idle", "run", "jump", "fall", "climb", "throw", "hurt", "fly", "spin" }) if (s.At(c, 0) == null) bad.Add($"Hero {h.Key}: sheet {h.Value.sheet} has no clip or frame '{c}'");
                Picture($"Hero {h.Key}: ", db, h.Value.rider, bad); if (h.Value.tall < 24 || h.Value.halfWidth < 4) bad.Add($"Hero {h.Key}: tall must be 24 or more and halfWidth 4 or more");
            }
            foreach (var l in db.Levels.Values) Level(db, l, bad);
            foreach (var c in db.Chapters) foreach (var s in c.stages)
            {
                if (!Registry.Stages.Has(s.type)) bad.Add($"Chapter {c.id}: unknown stage type '{s.type}'. Known: {Registry.Stages.Names}");
                if (!string.IsNullOrEmpty(s.level) && !db.Levels.ContainsKey(s.level)) bad.Add($"Chapter {c.id}: missing level '{s.level}'");
                if (!string.IsNullOrEmpty(s.music) && db.Music.Count > 0 && !db.Music.ContainsKey(s.music)) bad.Add($"Chapter {c.id}: missing music '{s.music}'"); if (s.type == "flight" && s.boss != "none" && !Registry.Bosses.Has(s.boss)) bad.Add($"Chapter {c.id}: unknown boss '{s.boss}'. Known: none, {Registry.Bosses.Names}");
                if (!string.IsNullOrEmpty(s.ahead) && db.Picture(s.ahead) == null) bad.Add($"Chapter {c.id}: missing picture '{s.ahead}'"); if (s.length <= 0) bad.Add($"Chapter {c.id}: the length of {s.type} must be more than 0");
                if (!string.IsNullOrEmpty(s.sky) && !db.Sheets.ContainsKey("@" + s.sky)) bad.Add($"Chapter {c.id}: missing sky '{s.sky}'"); foreach (var p in s.layers) if (!db.Sheets.ContainsKey("@" + p.image)) bad.Add($"Chapter {c.id}: missing backdrop '{p.image}'"); Effects($"Chapter {c.id}: ", s.effects, bad);
                string at = $"Chapter {c.id}, {s.title ?? s.type}: "; Hero(at, db, s.hero, bad); Picture(at, db, s.carry, bad); foreach (var h in s.hazards) if (System.Array.IndexOf(FlightStage.Hazards, h) < 0) bad.Add($"{at}unknown hazard '{h}'. Known: {string.Join(", ", FlightStage.Hazards)}");
                foreach (var a in s.actors) if (!string.IsNullOrEmpty(a.sheet) && a.sheet != "hero") { if (!db.Sheets.TryGetValue(a.sheet, out var who)) bad.Add($"{at}missing sheet '{a.sheet}'"); else if (who.At(a.image, 0) == null) bad.Add($"{at}sheet {a.sheet} has no clip or frame '{a.image}'"); }
                foreach (var q in s.cues) { if (q.line >= s.lines.Count) bad.Add($"{at}a cue waits for line {q.line}, which is not there"); if (!string.IsNullOrEmpty(q.sound) && db.Sfx.Count > 0 && !db.Sfx.ContainsKey(q.sound)) bad.Add($"{at}missing sound '{q.sound}'"); if (!string.IsNullOrEmpty(q.music) && db.Music.Count > 0 && !db.Music.ContainsKey(q.music)) bad.Add($"{at}missing music '{q.music}'"); }
                foreach (var g in s.gifts) if (System.Array.IndexOf(GiftsStage.Hazards, g.hazard) < 0) bad.Add($"{at}unknown power '{g.hazard}'. Known: {string.Join(", ", GiftsStage.Hazards)}"); if (s.type == "gifts" && s.gifts.Count == 0) bad.Add(at + "there are no gifts"); if (s.type == "scene" && s.lines.Count == 0) bad.Add(at + "nobody says anything");
            }
            foreach (var c in db.Chapters) Hero($"Chapter {c.id}: ", db, c.hero, bad);
            if (db.Chapters.Count == 0) bad.Add("There is no chapter to play");
            Menus(db, bad); return bad;
        }

        static void Hero(string at, ContentDb db, string id, List<string> bad) { if (!string.IsNullOrEmpty(id) && !db.Heroes.ContainsKey(id)) bad.Add($"{at}unknown hero '{id}'. Known: {string.Join(", ", db.Heroes.Keys)}"); }
        static void Picture(string at, ContentDb db, string id, List<string> bad) { if (!string.IsNullOrEmpty(id) && db.Picture(id) == null) bad.Add($"{at}missing picture '{id}'"); }

        static void Menus(ContentDb db, List<string> bad)
        {
            void Sound(string at, string id) { if (!string.IsNullOrEmpty(id) && db.Sfx.Count > 0 && !db.Sfx.ContainsKey(id)) bad.Add($"{at}missing sound '{id}'"); }
            var m = db.Menu; Sound("Menu: ", m.moveSound); Sound("Menu: ", m.chooseSound); if (m.nameLength < 1) bad.Add("Menu: nameLength must be 1 or more");
            var needed = new HashSet<string>(Session.NeededScreens); foreach (var s in m.screens) foreach (var i in s.items) { if (!Registry.Actions.Has(i.action)) bad.Add($"Menu screen {s.id}: unknown action '{i.action}'. Known: {Registry.Actions.Names}"); if (i.action == "open_save") needed.Add("save"); if (i.action == "open_load") needed.Add("load"); }
            foreach (var id in needed) if (m.Screen(id) == null) bad.Add($"Menu: there is no screen '{id}'");
            var names = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase); foreach (var p in db.Powers.powers)
            {
                Sound($"Power {p.id}: ", p.sound); if (p.names.Count == 0) bad.Add($"Power {p.id}: no name unlocks it"); if (p.damageTaken < 0 || p.damageDealt <= 0) bad.Add($"Power {p.id}: damageTaken must be 0 or more and damageDealt more than 0");
                foreach (var n in p.names) if (!names.Add(n.Trim())) bad.Add($"Power {p.id}: the name '{n}' already unlocks another power"); else if (n.Trim().Length > m.nameLength) bad.Add($"Power {p.id}: the name '{n}' is longer than the menu allows");
            }
        }

        static void Effects(string at, List<string> names, List<string> bad) { foreach (var n in names) if (!Registry.Effects.Has(n)) bad.Add($"{at}unknown effect '{n}'. Known: {Registry.Effects.Names}"); }
        static readonly string[] Ways = { "up", "down", "lever", "crawl", "fight" };
        static void Level(ContentDb db, LevelData l, List<string> bad)
        {
            string at = "Level " + l.id + ": "; if (l.tiles.Count == 0) { bad.Add(at + "no tiles"); return; }
            int w = l.tiles[0].Length; for (int i = 0; i < l.tiles.Count; i++) { if (l.tiles[i].Length != w) bad.Add($"{at}tile row {i} has {l.tiles[i].Length} letters, the first has {w}"); foreach (char c in l.tiles[i]) if (Tile.All.IndexOf(c) < 0) { bad.Add($"{at}row {i} uses unknown tile '{c}'"); break; } }
            if (!db.Sheets.TryGetValue(l.tileset ?? "", out var skin)) bad.Add(at + $"missing tileset '{l.tileset}'");
            var map = new TileMap(l); int sx = MathX.Floor(l.spawnX), sy = MathX.Floor(l.spawnY);
            if (map.Solid(sx, sy) || !map.Solid(sx, sy + 1)) bad.Add(at + "the start is not standing on ground");
            var ids = new HashSet<string>(); bool exit = false; foreach (var e in l.entities) if (!string.IsNullOrEmpty(e.id)) ids.Add(e.id);
            if (l.waves.Count > 0) ids.Add("waves"); foreach (var v in l.waves) { if (v.foes.Count == 0) bad.Add(at + "a wave has no foes"); foreach (var e in v.foes) if (!db.Foes.ContainsKey(e.type ?? "")) bad.Add($"{at}a wave has the unknown foe '{e.type}'. Known: {string.Join(", ", db.Foes.Keys)}"); }
            foreach (var e in l.entities)
            {
                exit |= e.type == "exit"; bool foe = db.Foes.ContainsKey(e.type ?? "");
                if (!foe && !Registry.Entities.Has(e.type)) bad.Add($"{at}unknown thing '{e.type}'. Known: {Registry.Entities.Names}, {string.Join(", ", db.Foes.Keys)}");
                if (e.x < 0 || e.x >= w || e.y < -1 || e.y >= l.tiles.Count) bad.Add($"{at}{e.type} at {e.x},{e.y} is off the map");
                if (e.type == "decor" && skin != null && skin.Frame(e.sprite) == null && db.Picture(e.sprite) == null) bad.Add($"{at}decor uses missing picture '{e.sprite}'");
                if (e.type == "breakable" || e.type == "house" || e.type == "friend" || e.type == "lamp") Picture($"{at}{e.type}: ", db, e.sprite, bad); if (e.type == "breakable") Picture($"{at}{e.type}: ", db, e.sprite + "_broken", bad);
                if (e.type == "exit" && !string.IsNullOrEmpty(e.needs) && !ids.Contains(e.needs)) bad.Add($"{at}the exit needs '{e.needs}', which nothing in the level gives");
                if (e.type == "barrier" && !ids.Contains(e.needs ?? "")) bad.Add($"{at}barrier at {e.x},{e.y} needs '{e.needs}', which nothing in the level gives");
            }
            for (int i = 0; i < l.way.Count; i++)
            {
                var p = l.way[i]; string stop = $"{at}place {i + 1} of the way "; if (!string.IsNullOrEmpty(p.how) && System.Array.IndexOf(Ways, p.how) < 0) bad.Add($"{stop}uses unknown how '{p.how}'. Known: {string.Join(", ", Ways)}");
                char under = p.x < 0 || p.x >= w || p.row < 1 || p.row >= l.tiles.Count ? ' ' : map.At(MathX.Floor(p.x), MathX.Floor(p.row)); if (under != Tile.Solid && under != Tile.Plank && under != Tile.Ladder) bad.Add($"{stop}at {p.x},{p.row} has no floor under it");
            }
            Effects(at, l.effects, bad); if (!exit) bad.Add(at + "there is no exit");
            foreach (var p in l.backdrop.layers) if (!db.Sheets.ContainsKey("@" + p.image)) bad.Add($"{at}missing backdrop '{p.image}'");
            if (!db.Sheets.ContainsKey("@" + l.backdrop.sky)) bad.Add($"{at}missing sky '{l.backdrop.sky}'");
        }
    }
}
