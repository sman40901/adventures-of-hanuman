using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hanuman.EditorTools
{
    /// <summary>Makes the Windows game: Builds/Windows/Hanuman.exe and the files next to it. The test version keeps F2, F5, Page Up and Page Down.</summary>
    public static class BuildGame
    {
        [MenuItem("Hanuman/Build Windows game", priority = 41)] public static void Windows() => Build("Builds/Windows");
        [MenuItem("Hanuman/Build Windows test version", priority = 42)] public static void WindowsTest() => Build("Builds/WindowsTest", "HANUMAN_TEST_KEYS");

        static void Build(string folder, params string[] defines)
        {
            ProjectSetup.Prepare(); Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath }, locationPathName = folder + "/Hanuman.exe", target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, extraScriptingDefines = defines
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception($"The game was not built: {report.summary.result}, {report.summary.totalErrors} errors. See the messages above.");
            Debug.Log($"The game is ready: {folder}/Hanuman.exe"); if (!Application.isBatchMode) EditorUtility.RevealInFinder(folder + "/Hanuman.exe");
        }
    }
}
