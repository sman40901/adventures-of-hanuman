using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hanuman.Core;
using Hanuman.Game;
using UnityEditor;
using UnityEngine;

namespace Hanuman.EditorTools
{
    /// <summary>One list for everything that can be exchanged: the look, the status panel, and every picture, sound, level and enemy. It writes Config/game.json.</summary>
    public sealed class SwapWindow : EditorWindow
    {
        static readonly string[] Kinds = { "sheet", "picture", "backdrop", "sound", "music", "level", "enemy" }, Titles = { "Sheets", "Pictures", "Backdrops", "Sounds", "Music", "Levels", "Enemies" };
        const string Itself = "(as it is)", EveryLook = "every look"; static string GamePath => ContentFolder.Root + "/Config/game.json";
        GameData game; ContentLoader content; int tab, scope, sheet; string filter = ""; Vector2 scroll; List<string> problems = new List<string>();

        [MenuItem("Hanuman/Swap", priority = 2)] static void Open() => GetWindow<SwapWindow>("Swap").minSize = new Vector2(520, 380);
        void OnEnable() => Refresh();
        void OnFocus() => Refresh();
        void Refresh()
        {
            try { game = File.Exists(GamePath) ? ContentFolder.Read<GameData>(GamePath) : new GameData(); content = ContentLoader.Load(Scope()?.name, false); problems = ContentCheck.Run(ContentLoader.Load(Scope()?.name).Db); } catch (ContentException e) { content = null; problems = new List<string> { e.Message }; }
        }
        LookData Scope() => scope > 0 && scope <= game.looks.Count ? game.looks[scope - 1] : null;
        void Save() { ContentFolder.Write(GamePath, game); Refresh(); }

        void OnGUI()
        {
            if (game == null) Refresh(); var looks = game.looks.Select(l => l.name).ToArray();
            using (new EditorGUILayout.HorizontalScope())
            {
                int now = System.Array.IndexOf(looks, game.look), pick = EditorGUILayout.Popup("Look of the game", now, looks); if (pick != now && pick >= 0) { game.look = looks[pick]; Save(); }
                if (GUILayout.Button("New look...", GUILayout.Width(90))) NamePrompt.Ask("New look", "Name of the look", "painted", NewLook);
            }
            var panels = Registry.Panels.All.ToArray(); int p = System.Array.IndexOf(panels, game.panel), q = EditorGUILayout.Popup("Status panel", p, panels); if (q != p && q >= 0) { game.panel = panels[q]; Save(); }
            int s = EditorGUILayout.Popup("Swaps below count for", Mathf.Min(scope, looks.Length), new[] { EveryLook }.Concat(looks).ToArray()); if (s != scope) { scope = s; Refresh(); }
            foreach (var bad in problems) EditorGUILayout.HelpBox(bad, MessageType.Warning); if (content == null) return;
            EditorGUILayout.Space(); tab = GUILayout.Toolbar(tab, Titles); filter = EditorGUILayout.TextField("Find", filter); string kind = Kinds[tab]; var db = content.Db;
            if (kind == "picture") { var sheets = Names("sheet").ToArray(); sheet = EditorGUILayout.Popup("In sheet", Mathf.Clamp(sheet, 0, sheets.Length - 1), sheets); }
            var names = Names(kind).ToList(); var shown = kind == "picture" ? names.Where(n => n.StartsWith(Names("sheet").ElementAt(sheet) + "/")) : names; var options = new[] { Itself }.Concat(names).ToArray();
            using (var v = new EditorGUILayout.ScrollViewScope(scroll)) { scroll = v.scrollPosition; foreach (var n in shown.ToList()) if (n.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) >= 0) Row(kind, n, names, options); }
            EditorGUILayout.HelpBox("Changes are saved at once. While the game runs, press F5 to see them and F2 to change the look.", MessageType.None);
        }

        IEnumerable<string> Names(string kind)
        {
            var db = content.Db; switch (kind)
            {
                case "sheet": return db.Sheets.Keys.Where(k => k[0] != '@').OrderBy(k => k); case "backdrop": return db.Sheets.Keys.Where(k => k[0] == '@').Select(k => k.Substring(1)).OrderBy(k => k);
                case "picture": return Names("sheet").Where(k => k != "font").SelectMany(k => db.Sheet(k).clips.Select(c => k + "/" + c.name).Concat(db.Sheet(k).frames.Select(f => k + "/" + f.name)).Distinct());
                case "sound": return db.Sfx.Keys.OrderBy(k => k); case "music": return db.Music.Keys.OrderBy(k => k); case "level": return db.Levels.Keys.OrderBy(k => k); default: return db.Foes.Keys.OrderBy(k => k);
            }
        }

        void Row(string kind, string name, List<string> names, string[] options)
        {
            var list = Scope()?.swaps ?? game.swaps; var swap = list.Find(w => w.kind == kind && w.from == name); int now = swap == null ? 0 : names.IndexOf(swap.to) + 1;
            using (new EditorGUILayout.HorizontalScope())
            {
                Preview(kind, name); GUILayout.Label(name, swap == null ? EditorStyles.label : EditorStyles.boldLabel, GUILayout.Width(170)); int pick = EditorGUILayout.Popup(now, options); Preview(kind, swap?.to ?? name);
                if (kind == "sheet" && Scope() != null && Scope().packs.Count > 0 && GUILayout.Button(new GUIContent("Repaint", "Copies this sheet into the look's art pack, where you can paint over it"), GUILayout.Width(66))) { Repaint(name, Scope().packs.Last()); GUIUtility.ExitGUI(); }
                if (pick == now) return; list.RemoveAll(w => w.kind == kind && w.from == name); if (pick > 0) list.Add(new SwapData { kind = kind, from = name, to = names[pick - 1] }); Save(); GUIUtility.ExitGUI();
            }
        }

        void Preview(string kind, string name)
        {
            var r = GUILayoutUtility.GetRect(34, 34, GUILayout.Width(34)); if (Event.current.type != EventType.Repaint) return; var db = content.Db; SheetData s = null; FrameData f = null;
            if (kind == "sheet") { s = db.Sheet(name); f = s.frames.FirstOrDefault(); } else if (kind == "backdrop") { s = db.Sheet("@" + name); f = s.frames[0]; } else if (kind == "picture") { int i = name.IndexOf('/'); s = db.Sheet(name.Substring(0, i)); f = s.At(name.Substring(i + 1), 0); }
            else if (kind == "enemy" && db.Foes.TryGetValue(name, out var foe) && db.Sheets.TryGetValue(foe.sheet ?? "", out s)) f = s.At(foe.walkClip, 0); if (f == null) return; var t = content.Picture(s.name); if (t == null) return;
            float k = Mathf.Min(r.width / f.w, r.height / f.h); var box = new Rect(r.x + (r.width - f.w * k) / 2, r.y + (r.height - f.h * k) / 2, f.w * k, f.h * k); GUI.DrawTextureWithTexCoords(box, t, new Rect(f.x / (float)s.width, 1 - (f.y + f.h) / (float)s.height, f.w / (float)s.width, f.h / (float)s.height));
        }

        // A new look starts as the current one plus an empty art pack of its own.
        void NewLook(string id)
        {
            if (game.looks.Exists(l => l.name == id)) { EditorUtility.DisplayDialog("New look", $"There is already a look called {id}.", "OK"); return; }
            var old = JsonUtility.FromJson<LookData>(JsonUtility.ToJson(game.Look(game.look))); old.name = id; old.packs.Add(id); Directory.CreateDirectory($"{ContentFolder.Root}/Packs/{id}/Sheets"); game.looks.Add(old); scope = game.looks.Count; Save(); Debug.Log($"Look {id} is ready. Press Repaint next to a sheet to get a copy you can paint over, or put any file into {ContentFolder.Root}/Packs/{id}, in the same subfolder and with the same name as the one it replaces.");
        }
        void Repaint(string name, string pack)
        {
            string to = $"{ContentFolder.Root}/Packs/{pack}/Sheets"; Directory.CreateDirectory(to); var made = new List<string>();
            foreach (var t in new[] { content.Picture(name), content.Normal(name) }) if (t != null) { string from = AssetDatabase.GetAssetPath(t), target = to + "/" + Path.GetFileName(from); if (!File.Exists(target)) { File.Copy(from, target); made.Add(target); } string json = Path.ChangeExtension(from, ".json"), j = to + "/" + Path.GetFileName(json); if (File.Exists(json) && !File.Exists(j)) { File.Copy(json, j); made.Add(j); } }
            AssetDatabase.Refresh(); if (made.Count == 0) ShowNotification(new GUIContent(name + " is already in " + pack)); else { var o = AssetDatabase.LoadAssetAtPath<Texture2D>(made[0]); Selection.activeObject = o; EditorGUIUtility.PingObject(o); } Refresh();
        }
    }
}
