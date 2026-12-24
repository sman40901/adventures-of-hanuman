using System.IO;
using Hanuman.Core;
using Hanuman.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hanuman.EditorTools
{
    /// <summary>The "Hanuman" menu.</summary>
    public static class HanumanMenu
    {
        [MenuItem("Hanuman/Play from the start", priority = 0)] static void PlayGame() => Play(null);
        public static void Play(string level)
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; ProjectSetup.EnsureScene(); EditorSceneManager.OpenScene(ProjectSetup.ScenePath);
            if (level != null) PlayerPrefs.SetString(GameRoot.TestLevelKey, level); else PlayerPrefs.DeleteKey(GameRoot.TestLevelKey); PlayerPrefs.Save(); EditorApplication.isPlaying = true;
        }
        [MenuItem("Hanuman/New level...", priority = 20)] static void NewLevel() => NamePrompt.Ask("New level", "Name of the level", "forest_path", id =>
        {
            string path = ContentFolder.LevelPath(id); if (File.Exists(path)) { EditorUtility.DisplayDialog("New level", $"There is already a level called {id}.", "OK"); return; }
            const int w = 60, h = 20, floor = 16; var l = new LevelData { id = id, title = id.Replace('_', ' '), spawnX = 3, spawnY = floor - 1 }; for (int y = 0; y < h; y++) { l.tiles.Add(y < floor ? "#" + new string(' ', w - 2) + "#" : new string('#', w)); l.back.Add(new string(' ', w)); }
            l.backdrop.layers.Add(new ParallaxData { image = "clouds_far", depth = .05f, y = 150, drift = 2 }); l.backdrop.layers.Add(new ParallaxData { image = "mountains_far", depth = .1f, y = 92 }); l.backdrop.layers.Add(new ParallaxData { image = "mountains_near", depth = .24f, y = 138 });
            l.entities.Add(new EntityData { type = "gem", x = 12, y = floor - 1 }); l.entities.Add(new EntityData { type = "boar", x = 30, y = floor - 1, a = 24, b = 36 }); l.entities.Add(new EntityData { type = "exit", x = w - 4, y = floor - 1 }); ContentFolder.Write(path, l); LevelEditorWindow.Open(id);
        });
        [MenuItem("Hanuman/New enemy...", priority = 21)] static void NewFoe() => NamePrompt.Ask("New enemy", "Name of the enemy", "wolf", id =>
        {
            string path = $"{ContentFolder.Root}/Foes/{id}.json"; if (File.Exists(path)) { EditorUtility.DisplayDialog("New enemy", $"There is already an enemy called {id}.", "OK"); return; }
            // It borrows the boar's pictures until its own sheet exists, so it can be placed and played at once.
            ContentFolder.Write(path, new FoeData { id = id, sheet = "boar", behaviour = "patroller", hp = 2, attackClip = "charge", centerY = -18, hitW = 32, hitH = 27, touchW = 32, touchH = 36 }); Select(path); Debug.Log($"{id} is ready to place in the level editor. When you have art, drop {id}@64x48.png into Resources/Sheets and set \"sheet\" to \"{id}\". Behaviours: {Registry.Behaviours.Names}");
        });
        [MenuItem("Hanuman/New chapter...", priority = 22)] static void NewChapter() => NamePrompt.Ask("New chapter", "Name of the chapter", "thunderbolt", id =>
        {
            int n = Directory.GetFiles(ContentFolder.Root + "/Chapters", "*.json").Length + 1; string path = $"{ContentFolder.Root}/Chapters/{n:00}_{id}.json";
            var c = new ChapterData { id = id, title = id.Replace('_', ' ') }; c.stages.Add(new StageData { type = "story", music = "wonder", lines = { "The first line of the new chapter.", "The second line." } }); ContentFolder.Write(path, c); Select(path);
        });
        [MenuItem("Hanuman/Check all content", priority = 40)] public static void Check()
        {
            AssetDatabase.Refresh(); try { var bad = ContentCheck.Run(ContentLoader.Load().Db); foreach (var b in bad) Debug.LogError(b); if (bad.Count == 0) Debug.Log("All content is fine."); } catch (ContentException e) { Debug.LogError(e.Message); }
        }
        [MenuItem("Assets/Hanuman/Make normal map", true)] static bool CanMakeNormal() => Selection.activeObject is Texture2D;
        [MenuItem("Assets/Hanuman/Make normal map")] static void MakeNormal()
        {
            foreach (var o in Selection.objects) if (o is Texture2D)
            {
                string path = AssetDatabase.GetAssetPath(o), target = Path.ChangeExtension(path, null) + "_n.png"; if (path.EndsWith("_n.png") || File.Exists(target) && !EditorUtility.DisplayDialog("Make normal map", $"Replace {Path.GetFileName(target)}?", "Replace", "Cancel")) continue;
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(path)); int w = t.width, h = t.height; var px = t.GetPixels32(); var top = new byte[w * h * 4];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var p = px[(h - 1 - y) * w + x]; int i = (y * w + x) * 4; top[i] = p.r; top[i + 1] = p.g; top[i + 2] = p.b; top[i + 3] = p.a; }
                var n = ArtTools.NormalMap(top, w, h); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = (y * w + x) * 4; px[(h - 1 - y) * w + x] = new Color32(n[i], n[i + 1], n[i + 2], n[i + 3]); }
                var made = new Texture2D(w, h, TextureFormat.RGBA32, false); made.SetPixels32(px); File.WriteAllBytes(target, made.EncodeToPNG()); Object.DestroyImmediate(t); Object.DestroyImmediate(made); AssetDatabase.ImportAsset(target);
            }
        }
        static void Select(string path) { var o = AssetDatabase.LoadAssetAtPath<TextAsset>(path); Selection.activeObject = o; EditorGUIUtility.PingObject(o); }
    }

    /// <summary>Asks for one name.</summary>
    public sealed class NamePrompt : EditorWindow
    {
        string label, value; System.Action<string> done;
        public static void Ask(string title, string label, string example, System.Action<string> done) { var w = CreateInstance<NamePrompt>(); w.titleContent = new GUIContent(title); w.label = label; w.value = example; w.done = done; w.minSize = w.maxSize = new Vector2(340, 74); w.ShowUtility(); }
        void OnGUI()
        {
            value = EditorGUILayout.TextField(label, value); string id = ContentFolder.CleanId(value); EditorGUILayout.LabelField("File name", id); GUI.enabled = id.Length > 0;
            if (GUILayout.Button("Create")) { var f = done; Close(); f(id); GUIUtility.ExitGUI(); }
        }
    }
}
