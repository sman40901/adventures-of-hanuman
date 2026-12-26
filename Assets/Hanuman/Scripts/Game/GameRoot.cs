using System;
using Hanuman.Core;
using UnityEngine;

namespace Hanuman.Game
{
    /// <summary>The only object the scene needs. It loads the content, runs the engine 60 times a second and passes the result to the screen and speakers.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        /// <summary>The level editor writes a level id here so that Play starts in that level.</summary>
        public const string TestLevelKey = "hanuman.testLevel";
        [Tooltip("Where to start, for testing. 0, 0 is the title screen.")] public int startChapter, startStage;
        [Tooltip("A look from Config/game.json. Empty takes the one chosen there. F2 changes it while playing.")] public string look = "";
        ContentLoader content; GameFlow game; Frame frame; IFrameView view; ISoundOutput sound; IInputSource input; float owed; string error, testLevel = "";

        void Awake()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1; view = TryGetComponent<IFrameView>(out var v) ? v : gameObject.AddComponent<FrameRenderer>(); sound = TryGetComponent<ISoundOutput>(out var o) ? o : gameObject.AddComponent<SoundPlayer>(); input = TryGetComponent<IInputSource>(out var i) ? i : new PlayerInput(); Load(startChapter, startStage);
        }

        void Load(int chapter, int stage)
        {
            error = null; game = null;
            try
            {
                content = ContentLoader.Load(look); if (PlayerPrefs.HasKey(TestLevelKey)) testLevel = PlayerPrefs.GetString(TestLevelKey);
                if (content.Db.Levels.ContainsKey(testLevel)) { content.Db.Chapters.Insert(0, new ChapterData { id = "test", stages = { new StageData { type = "platform", level = testLevel, music = "shrine" } } }); chapter = stage = 0; } PlayerPrefs.DeleteKey(TestLevelKey);
                foreach (var problem in ContentCheck.Run(content.Db)) Debug.LogWarning("Content: " + problem);
                view.Setup(content); sound.Setup(content); frame = new Frame(content.Db); game = new GameFlow(content.Db, Environment.TickCount); if (chapter > 0 || stage > 0) game.GoTo(chapter, stage);
            }
            catch (Exception e) { Fail(e); }
        }
        void Fail(Exception e) { error = e.Message; Debug.LogException(e, this); game = null; }

        void Update()
        {
            if (TestKeys) DevKeys(); if (game == null) return;
            if (input.PausePressed) { game.Paused = !game.Paused; input.Forget(); } if (input.MutePressed) sound.Muted = !sound.Muted;
            if (!game.Paused) input.Gather(); owed = Mathf.Min(owed + Time.unscaledDeltaTime, .1f);
            try
            {
                while (owed >= GameFlow.Dt) { owed -= GameFlow.Dt; game.Step(input.Take()); }
                foreach (var s in game.G.Sounds) sound.Effect(s); game.G.Sounds.Clear(); sound.Music(game.G.Music, game.Paused, Time.unscaledDeltaTime); game.Draw(frame); view.Show(frame);
            }
            catch (Exception e) { Fail(e); }
        }

#if HANUMAN_TEST_KEYS
        static bool TestKeys => true;
#else
        static bool TestKeys => Application.isEditor || Debug.isDebugBuild;
#endif
        void NextLook() { var all = content.Db.Game.looks; if (all.Count < 2) return; look = all[(all.FindIndex(l => l.name == content.Db.Look.name) + 1) % all.Count].name; Debug.Log("Look: " + look); }
        // F5 loads all files again and restarts this stage, F2 does the same with the next look. Page Down and Page Up move between stages.
        void DevKeys()
        {
            int c = game?.Chapter ?? 0, s = game?.Index ?? 0; if (Input.GetKeyDown(KeyCode.F2) && content?.Db != null) { NextLook(); Load(c, s); } if (Input.GetKeyDown(KeyCode.F5)) Load(c, s); if (game == null) return;
            if (Input.GetKeyDown(KeyCode.PageDown)) game.GoTo(c, s + 1); if (Input.GetKeyDown(KeyCode.PageUp)) game.GoTo(c, Mathf.Max(0, s - 1));
        }
        void OnApplicationFocus(bool focused) { if (!focused && game != null && !Application.isEditor) game.Paused = true; }
        void OnGUI() { if (error != null) GUI.Label(new Rect(20, 20, Screen.width - 40, Screen.height - 40), "Something in the content is wrong:\n\n" + error + "\n\nFix the file and press F5."); }
    }
}
