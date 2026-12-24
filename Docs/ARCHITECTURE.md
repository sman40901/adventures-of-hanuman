# Software design

## Goals

1. **Adding is easy.** A level, enemy, sprite, sound or chapter is a file. New rules are one class. Neither needs changes to existing code.
2. **The Gods look.** Pixel art at 640 x 360, lit by torches and the sun, with weighty movement.
3. **Safe to change.** Mistakes in content are reported in words, and an automated player checks that the game can still be finished.
4. **Lasts.** The game rules do not depend on Unity's version or its render pipeline.

## Overview

```
 Resources (files)        Hanuman.Core (plain C#)                 Hanuman.Game (Unity)
 -----------------        -----------------------                 --------------------
 Chapters  Levels  --->   ContentDb                    <--------  ContentLoader
 Foes  Sheets             GameFlow -> Stage -> things
 Backdrops  Audio            ^                  |
 Config                      | Intent           | Frame, sounds
                             |                  v
                          PlayerInput        FrameRenderer, SoundPlayer

 Hanuman.Editor: level editor, menus, import rules, first-run setup
 Hanuman.Tests:  content checks, movement checks, the automated player
```

| Assembly | Job | May use |
|---|---|---|
| `Hanuman.Core` | all rules, movement, enemies, stages, and what to draw | nothing, not even Unity |
| `Hanuman.Game` | files in, buttons in, pixels and sound out | Core, Unity |
| `Hanuman.Editor` | tools for making content | Core, Game, the Unity editor |
| `Hanuman.Tests` | checks | Core |

## How one step works

1. `PlayerInput` turns keys or gamepad into an `Intent`: direction, jump, action.
2. `GameRoot` calls `GameFlow.Step(intent)` exactly 60 times a second, whatever the screen speed.
3. `GameFlow` runs the current `Stage`. When it is done, the next one in the chapter starts. When strength runs out, Hanuman rests and the stage resumes from the last checkpoint.
4. `GameFlow.Draw(frame)` fills a `Frame`: a list of pictures, lamps and colours.
5. `FrameRenderer` draws that list. `SoundPlayer` plays the sounds that were asked for.

## Main decisions

**The rules are plain C#, separate from Unity.** They run and are tested in under a second without the editor. A robot can play the whole chapter. The cost is that levels are not ordinary Unity scenes, so the project has its own level editor.

**Movement does not use Unity physics.** Old platform games feel exact because the rules are exact. Hanuman is a box against a grid, with numbers in `Config/hero.json`. Physics engines add bounce and slide that have to be fought.

**Content is JSON, not ScriptableObjects.** Text files can be read, compared in Git, edited by anyone and loaded again while the game runs. The cost is no drag and drop in the Inspector. The level editor and the content check make up for that.

**Names, not lists.** `[Named("charger")]` on a class makes that word usable in files. `Registry` finds the classes by itself, so nobody has to edit a central switch.

**The picture is data.** Stages say what to draw; they never touch Unity objects. This keeps drawing order simple, lets tests look at a frame, and holds all graphics code in one class and four shaders.

**Own lighting shader.** Each sprite has a colour picture and a normal map. The shader adds one key light, up to 16 lamps and a metallic shine, then limits the colours with dithering. It avoids pipeline-specific code. The Built-in pipeline is used for now because it needs no setup. Unity is phasing it out, so a move to URP is expected later and should stay inside `FrameRenderer` and the shaders.

**`Resources` for loading.** It is the simplest thing that works and suits a game of this size. When memory or download size matters, replace `ContentLoader` with Addressables; nothing else knows where files come from.

## Where things are

```
Assets/Hanuman/
  Resources/        all content, see ADDING_CONTENT.md
  Scripts/Core/     Data (file formats, checks), Platform (hero, foes, things, tiles), Stages
  Scripts/Game/     GameRoot, ContentLoader, FrameRenderer, PlayerInput, SoundPlayer
  Scripts/Editor/   level editor, menus, import rules, setup
  Tests/
Tools/ArtGenerator/   makes the current art and sound (Node.js)
Tools/HeadlessTests/  runs the tests without Unity: dotnet test Tools/HeadlessTests
```

Positions in Core are in pixels with y pointing down, like the text maps. Only `FrameRenderer` turns them into Unity's y-up space.

## Tests

In Unity: **Window > General > Test Runner > EditMode**. Without Unity: `dotnet test Tools/HeadlessTests` (needs the .NET SDK).

When you add a level, copy the route idea in `Tests/Robot.cs`: a list of points for the automated player. The test then fails if a later change makes the level impossible.

## Not built yet

| Next | Where it fits |
|---|---|
| Saving progress between sessions | a store behind `GameFlow` holding chapter, stage and checkpoint |
| Touch controls | a second source of `Intent` next to `PlayerInput` |
| A shop between levels, as in Gods | a new `Stage`, spending `GameContext.Gems` |
| Boss arenas on foot | a `PlatformStage` subclass, or a `FoeBehaviour` with phases |
| Growing and shrinking | a state in `Hero`, with its own box size and sheet |
| Other languages | texts already live in files; add a folder per language in `ContentLoader` |

## Fonts

The pictures in the `font` and `title` sheets are drawn from VT323 and Yatra One, both under the SIL Open Font License.
