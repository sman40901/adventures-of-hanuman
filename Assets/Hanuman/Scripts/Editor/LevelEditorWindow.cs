using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hanuman.Core;
using UnityEditor;
using UnityEngine;

namespace Hanuman.EditorTools
{
    /// <summary>Paints levels. Left mouse places, right mouse erases, the wheel scrolls. Things can be picked, moved and edited on the right.</summary>
    public sealed class LevelEditorWindow : EditorWindow
    {
        enum Tool { Tiles, BackWall, Things, Start }
        static readonly (char code, string name, Color color)[] Fronts = { (Tile.Solid, "Stone", new Color(.62f, .36f, .24f)), (Tile.Ladder, "Ladder", new Color(.85f, .6f, .2f)), (Tile.Plank, "Plank", new Color(.6f, .4f, .2f)), (Tile.Spikes, "Spikes", new Color(.8f, .8f, .9f)) };
        static readonly (char code, string name, Color color)[] Backs = { (Tile.BackWall, "Shrine wall", new Color(.24f, .24f, .36f)), (Tile.BackRock, "Rock", new Color(.32f, .2f, .24f)) };
        string id; LevelData level; Tool tool; int brush; string thing = "gem"; EntityData picked; bool dirty, dragging; Vector2 scroll, side; float zoom = 20; readonly List<string> undo = new List<string>(); Texture2D tiles; SheetData skin; string skinName; List<string> problems = new List<string>();

        [MenuItem("Hanuman/Level editor", priority = 1)] static void Menu() => Open(null);
        public static void Open(string level) { var w = GetWindow<LevelEditorWindow>("Level editor"); w.minSize = new Vector2(760, 420); if (level != null) w.LoadLevel(level); }
        static string[] Levels => Directory.GetFiles(ContentFolder.Root + "/Levels", "*.json").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n).ToArray();
        static string[] ThingNames => Registry.Entities.All.Concat(Directory.GetFiles(ContentFolder.Root + "/Foes", "*.json").Select(Path.GetFileNameWithoutExtension)).ToArray();

        void OnEnable() { wantsMouseMove = false; if (level == null) { var all = Levels; if (!string.IsNullOrEmpty(id) && all.Contains(id)) LoadLevel(id); else if (all.Length > 0) LoadLevel(all[0]); } }
        void LoadLevel(string name)
        {
            if (dirty && !EditorUtility.DisplayDialog("Level editor", $"{id} has changes that are not saved.", "Discard them", "Keep editing")) return;
            id = name; level = ContentFolder.Read<LevelData>(ContentFolder.LevelPath(name)); level.id = name; picked = null; dirty = false; undo.Clear(); problems.Clear(); Square(); Repaint();
        }
        // Makes every row the same length, so painting never falls outside a string.
        void Square() { int w = Mathf.Max(20, level.tiles.Count == 0 ? 60 : level.tiles.Max(r => r.Length)); if (level.tiles.Count == 0) level.tiles.Add(""); while (level.back.Count < level.tiles.Count) level.back.Add(""); for (int y = 0; y < level.tiles.Count; y++) { level.tiles[y] = level.tiles[y].PadRight(w); level.back[y] = level.back[y].PadRight(w).Substring(0, w); } }
        void Remember() { undo.Add(JsonUtility.ToJson(level)); if (undo.Count > 60) undo.RemoveAt(0); dirty = true; }
        void Undo() { if (undo.Count == 0) return; level = JsonUtility.FromJson<LevelData>(undo[undo.Count - 1]); undo.RemoveAt(undo.Count - 1); picked = null; dirty = true; }
        void Save() { ContentFolder.Write(ContentFolder.LevelPath(id), level); dirty = false; CheckLevel(); }
        void CheckLevel() { AssetDatabase.Refresh(); try { problems = ContentCheck.Run(Game.ContentLoader.Load().Db).Where(p => p.StartsWith("Level " + id + ":")).ToList(); } catch (ContentException e) { problems = new List<string> { e.Message }; } }

        void OnGUI()
        {
            Toolbar(); if (level == null) { EditorGUILayout.HelpBox("Make a level with Hanuman > New level.", MessageType.Info); return; }
            using (new EditorGUILayout.HorizontalScope()) { using (var v = new EditorGUILayout.ScrollViewScope(side, GUILayout.Width(230))) { side = v.scrollPosition; Palette(); } Canvas(); }
            var e = Event.current; if (e.type == EventType.KeyDown && (e.control || e.command)) { if (e.keyCode == KeyCode.Z) { Undo(); e.Use(); } if (e.keyCode == KeyCode.S) { Save(); e.Use(); } } Repaint();
        }

        void Toolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var all = Levels; int now = System.Array.IndexOf(all, id), pick = EditorGUILayout.Popup(now, all, EditorStyles.toolbarPopup, GUILayout.Width(180)); if (pick != now && pick >= 0) LoadLevel(all[pick]); if (level == null) return;
                if (GUILayout.Button(dirty ? "Save *" : "Save", EditorStyles.toolbarButton, GUILayout.Width(60))) Save(); if (GUILayout.Button("Undo", EditorStyles.toolbarButton, GUILayout.Width(50))) Undo();
                if (GUILayout.Button("Play this level", EditorStyles.toolbarButton, GUILayout.Width(100))) { Save(); HanumanMenu.Play(id); GUIUtility.ExitGUI(); }
                if (GUILayout.Button("Add to chapter", EditorStyles.toolbarButton, GUILayout.Width(100))) { Save(); string c = ContentFolder.LastChapter(); ShowNotification(new GUIContent(c == null ? "There is no chapter yet" : ContentFolder.AddToChapter(c, id) ? "Added to " + Path.GetFileNameWithoutExtension(c) : "It is already in that chapter")); }
                GUILayout.FlexibleSpace(); GUILayout.Label("Zoom"); zoom = GUILayout.HorizontalSlider(zoom, 8, 40, GUILayout.Width(100));
            }
        }

        void Palette()
        {
            tool = (Tool)GUILayout.SelectionGrid((int)tool, new[] { "Tiles", "Back wall", "Things", "Start" }, 2); EditorGUILayout.Space();
            if (tool == Tool.Tiles || tool == Tool.BackWall) { var set = tool == Tool.Tiles ? Fronts : Backs; brush = GUILayout.SelectionGrid(Mathf.Min(brush, set.Length - 1), set.Select(t => t.name).ToArray(), 2); EditorGUILayout.HelpBox("Left paints, right erases.", MessageType.None); }
            if (tool == Tool.Start) EditorGUILayout.HelpBox("Click the cell where Hanuman starts. It needs stone below it.", MessageType.None);
            if (tool == Tool.Things) { var names = ThingNames; int n = Mathf.Max(0, System.Array.IndexOf(names, thing)); thing = names[EditorGUILayout.Popup("Place", n, names)]; EditorGUILayout.HelpBox("Click an empty cell to place, a thing to pick it, drag to move, right click to remove.", MessageType.None); if (picked != null) Inspect(picked); }
            EditorGUILayout.Space(); EditorGUILayout.LabelField("Size", $"{level.tiles[0].Length} x {level.tiles.Count}");
            using (new EditorGUILayout.HorizontalScope()) { if (GUILayout.Button("Wider")) Resize(10, 0); if (GUILayout.Button("Narrower")) Resize(-10, 0); }
            using (new EditorGUILayout.HorizontalScope()) { if (GUILayout.Button("Taller")) Resize(0, 4); if (GUILayout.Button("Lower")) Resize(0, -4); }
            foreach (var p in problems) EditorGUILayout.HelpBox(p, MessageType.Warning);
        }
        // New rows are added at the top, where there is usually sky, so everything moves down with them.
        void Resize(int dw, int dh)
        {
            int w = level.tiles[0].Length + dw, h = level.tiles.Count + dh; if (w < 20 || h < 12) return; Remember();
            for (int i = 0; i < dh; i++) { level.tiles.Insert(0, ""); level.back.Insert(0, ""); } for (int i = 0; i < -dh; i++) { level.tiles.RemoveAt(0); level.back.RemoveAt(0); }
            for (int y = 0; y < h; y++) { level.tiles[y] = level.tiles[y].PadRight(w).Substring(0, w); level.back[y] = level.back[y].PadRight(w).Substring(0, w); } level.spawnY += dh; foreach (var e in level.entities) e.y += dh;
        }

        void Inspect(EntityData e)
        {
            EditorGUILayout.Space(); EditorGUILayout.LabelField(e.type, EditorStyles.boldLabel); EditorGUI.BeginChangeCheck(); string before = JsonUtility.ToJson(level); var at = EditorGUILayout.Vector2Field("Cell", new Vector2(e.x, e.y)); string name = Field("Id", e.id), needs = e.needs, sprite = e.sprite, text = e.text; float a = e.a, b = e.b;
            if (e.type == "barrier") needs = Field("Opened by id", needs); if (e.type == "decor" || e.type == "person" || e.type == "key") sprite = Field("Picture", sprite); if (e.type == "firemouth") a = EditorGUILayout.Toggle("Faces right", a > 0) ? 1 : 0;
            if (File.Exists($"{ContentFolder.Root}/Foes/{e.type}.json")) { a = EditorGUILayout.FloatField("Walks from column", a); b = EditorGUILayout.FloatField("to column", b); }
            EditorGUILayout.LabelField("Text"); text = EditorGUILayout.TextArea(text ?? "", GUILayout.MinHeight(40)); if (!EditorGUI.EndChangeCheck()) return;
            undo.Add(before); dirty = true; e.x = at.x; e.y = at.y; e.id = name; e.needs = needs; e.sprite = sprite; e.text = text; e.a = a; e.b = b;
        }
        static string Field(string label, string v) => EditorGUILayout.TextField(label, v ?? "");

        void Canvas()
        {
            int w = level.tiles[0].Length, h = level.tiles.Count; var view = GUILayoutUtility.GetRect(10, 10000, 10, 10000); scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w * zoom, h * zoom));
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(new Rect(0, 0, w * zoom, h * zoom), new Color(.16f, .12f, .26f)); Skin(); int x0 = Mathf.Max(0, (int)(scroll.x / zoom)), x1 = Mathf.Min(w, x0 + (int)(view.width / zoom) + 2), y0 = Mathf.Max(0, (int)(scroll.y / zoom)), y1 = Mathf.Min(h, y0 + (int)(view.height / zoom) + 2);
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    var r = new Rect(x * zoom, y * zoom, zoom, zoom); foreach (var t in Backs) if (level.back[y][x] == t.code) Cell(r, t.code == Tile.BackWall ? "wall_" : "cave_", x, y, t.color, .6f); foreach (var t in Fronts) if (level.tiles[y][x] == t.code) Cell(r, t.code == Tile.Solid ? "floor_" : t.name.ToLowerInvariant(), x, y, t.color, 1);
                }
                if (zoom > 14) { for (int x = x0; x <= x1; x++) EditorGUI.DrawRect(new Rect(x * zoom, y0 * zoom, 1, (y1 - y0) * zoom), new Color(1, 1, 1, .05f)); for (int y = y0; y <= y1; y++) EditorGUI.DrawRect(new Rect(x0 * zoom, y * zoom, (x1 - x0) * zoom, 1), new Color(1, 1, 1, .05f)); }
                foreach (var e in level.entities) Marker(e.x, e.y, e.type, e == picked ? Color.yellow : Hue(e.type)); Marker(level.spawnX, level.spawnY, "START", Color.green);
            }
            Mouse(w, h); GUI.EndScrollView();
        }
        void Skin() { if (skinName == level.tileset && tiles != null) return; skinName = level.tileset; tiles = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ContentFolder.Root}/Sheets/{skinName}.png"); string j = $"{ContentFolder.Root}/Sheets/{skinName}.json"; skin = File.Exists(j) ? ContentFolder.Read<SheetData>(j) : null; }
        void Cell(Rect r, string name, int x, int y, Color fallback, float bright)
        {
            var f = skin?.Frame(name.EndsWith("_") ? name + x % 4 + y % 4 : name); if (f == null || tiles == null) { EditorGUI.DrawRect(r, fallback); return; }
            var old = GUI.color; GUI.color = new Color(bright, bright, bright, 1); r.height *= f.h / 32f / skin.scale; GUI.DrawTextureWithTexCoords(r, tiles, new Rect(f.x / (float)skin.width, 1 - (f.y + f.h) / (float)skin.height, f.w / (float)skin.width, f.h / (float)skin.height)); GUI.color = old;
        }
        static Color Hue(string s) { int n = 0; foreach (char c in s ?? "") n = n * 31 + c & 0xffff; return Color.HSVToRGB(n % 97 / 97f, .6f, 1); }
        void Marker(float x, float y, string text, Color c) { var r = new Rect(x * zoom + 2, y * zoom + 2, zoom - 4, zoom - 4); EditorGUI.DrawRect(r, new Color(c.r, c.g, c.b, .55f)); var old = GUI.color; GUI.color = c; GUI.Label(new Rect(r.x, r.y - 2, 120, 18), text, EditorStyles.miniLabel); GUI.color = old; }

        void Mouse(int w, int h)
        {
            var e = Event.current; if (e.type == EventType.MouseUp) dragging = false; if (e.type != EventType.MouseDown && e.type != EventType.MouseDrag || e.button > 1) return; int x = Mathf.FloorToInt(e.mousePosition.x / zoom), y = Mathf.FloorToInt(e.mousePosition.y / zoom); if (x < 0 || y < 0 || x >= w || y >= h) return;
            bool down = e.type == EventType.MouseDown, erase = e.button == 1; if (down) GUI.FocusControl(null);
            switch (tool)
            {
                case Tool.Start: if (down) { Remember(); level.spawnX = x; level.spawnY = y; } break;
                case Tool.Things:
                    var here = level.entities.LastOrDefault(t => Mathf.Abs(t.x - x) < .75f && Mathf.Abs(t.y - y) < .75f);
                    if (down) { Remember(); if (erase) { if (here != null) level.entities.Remove(here); picked = null; } else if (here != null) { picked = here; dragging = true; } else { picked = new EntityData { type = thing, x = x, y = y, a = IsFoe(thing) ? Mathf.Max(0, x - 3) : 0, b = IsFoe(thing) ? x + 4 : 0, sprite = thing == "decor" ? "window" : thing == "person" ? "anjana" : "" }; level.entities.Add(picked); dragging = true; } }
                    else if (dragging && picked != null) { if (picked.x != x && IsFoe(picked.type)) { picked.a += x - picked.x; picked.b += x - picked.x; } picked.x = x; picked.y = y; } break;
                default: if (down) Remember(); Paint(tool == Tool.Tiles ? level.tiles : level.back, x, y, erase ? Tile.Empty : (tool == Tool.Tiles ? Fronts : Backs)[Mathf.Min(brush, (tool == Tool.Tiles ? Fronts : Backs).Length - 1)].code); break;
            }
            e.Use();
        }
        static bool IsFoe(string type) => File.Exists($"{ContentFolder.Root}/Foes/{type}.json");
        static void Paint(List<string> rows, int x, int y, char c) { var r = rows[y].ToCharArray(); r[x] = c; rows[y] = new string(r); }
    }
}
