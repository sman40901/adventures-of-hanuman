using System.IO;
using System.Linq;
using Hanuman.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hanuman.EditorTools
{
    /// <summary>Makes a fresh copy of the project playable: creates the one scene, puts it in the build and sets what the shaders rely on.</summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Hanuman/Hanuman.unity";
        static ProjectSetup() => EditorApplication.delayCall += FirstRun;
        static void FirstRun()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += FirstRun; return; } if (File.Exists(ScenePath) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            Prepare(); if (!Application.isBatchMode) EditorSceneManager.OpenScene(ScenePath); Debug.Log("Hanuman is ready. Press Play, or open the Hanuman menu.");
        }
        /// <summary>The settings and the scene the game needs. Safe to run again.</summary>
        public static void Prepare()
        {
            // The palette is mixed in gamma space, like the games it takes after.
            PlayerSettings.colorSpace = ColorSpace.Gamma; PlayerSettings.productName = "Hanuman"; PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720; PlayerSettings.runInBackground = false;
            UseKeyboardInput(); EnsureScene(); AssetDatabase.SaveAssets();
        }
        // Some Unity templates switch the classic Input class off. PlayerInput needs it, so turn both systems on.
        static void UseKeyboardInput()
        {
            var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset"); if (all.Length == 0) return; var o = new SerializedObject(all[0]); var p = o.FindProperty("activeInputHandler");
            if (p == null || p.intValue != 1) return; p.intValue = 2; o.ApplyModifiedPropertiesWithoutUndo(); Debug.LogWarning("Hanuman switched on keyboard input. Restart the Unity editor once so that it takes effect.");
        }
        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Hanuman").AddComponent<GameRoot>(); EditorSceneManager.SaveScene(s, ScenePath); }
            if (EditorBuildSettings.scenes.All(b => b.path != ScenePath)) EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(EditorBuildSettings.scenes).ToArray();
        }
    }
}
