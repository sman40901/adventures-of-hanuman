# Software design

## Goals

1. **Adding is easy.** A level, enemy, sprite, sound or chapter is a file. New rules are one class. Neither needs changes to existing code.
2. **Swapping is easy.** Every picture, sound, look and module can be exchanged without touching what uses it. See [SWAPPING.md](SWAPPING.md).
3. **The Gods look.** Pixel art, lit by torches and the sun, with weighty movement.
4. **Safe to change.** Mistakes in content are reported in words, and an automated player checks that the game can still be finished.
5. **Lasts.** The game rules do not depend on Unity's version or its render pipeline.

## Overview

```
 Resources (files)        Hanuman.Core (plain C#)                 Hanuman.Game (Unity)
 -----------------        -----------------------                 --------------------
 Chapters  Levels  --->   ContentBuilder -> ContentDb  <--------  ContentLoader
 Packs                       (base, packs, swaps)
 Foes  Sheets             GameFlow -> Stage -> things
 Backdrops  Audio            ^                  |
 Config                      | Intent           | Frame, sounds
                             |                  v
                        IInputSource     IFrameView, ISoundOutput
                          PlayerInput      FrameRenderer, SoundPlayer

 Hanuman.Editor: level editor, swap window, menus, import rules, first-run setup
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
2. `GameRoot` calls `Session.Step(intent)` exactly 60 times a second, whatever the screen speed. `Session` holds the player, the menus and the saved games, and passes the step on to `GameFlow` unless a menu is open. See [MENUS_AND_SAVES.md](MENUS_AND_SAVES.md).
3. `GameFlow` runs the current `Stage`. When it is done, the next one in the chapter starts. When strength runs out, Hanuman rests and the stage resumes from the last checkpoint.
4. `GameFlow.Draw(frame)` fills a `Frame`: a list of pictures, lamps and colours.
5. `FrameRenderer` draws that list. `SoundPlayer` plays the sounds that were asked for.

## How swapping works

`ContentBuilder` puts the content together in three steps: the base files, then the art packs of the chosen look, then the swap table from `Config/game.json`. The result is a `ContentDb`, where each name leads to a file. The rest of the game asks for names only, so it cannot tell whether something was swapped.

- A pack replaces files by name, one at a time. A repainted `.png` without a `.json` keeps the base layout.
- All swaps look at how things were before any swap, so two things can trade places.
- A sheet knows how fine it is (`scale`). `Frame` turns that into game pixels, so fine and chunky art have the same size on screen and in the rules.
- Behaviour is chosen by name through `Registry`. Unity-side parts are chosen by what sits on the scene object.

## Main decisions

**The rules are plain C#, separate from Unity.** They run and are tested in under a second without the editor. A robot can play the whole chapter. The cost is that levels are not ordinary Unity scenes, so the project has its own level editor.

**Movement does not use Unity physics.** Old platform games feel exact because the rules are exact. Hanuman is a box against a grid, with numbers in `Config/hero.json`. Physics engines add bounce and slide that have to be fought.

**Content is JSON, not ScriptableObjects.** Text files can be read, compared in Git, edited by anyone and loaded again while the game runs. The cost is no drag and drop in the Inspector. The level editor and the content check make up for that.

**Names, not lists.** `[Named("charger")]` on a class makes that word usable in files. `Registry` finds the classes by itself, so nobody has to edit a central switch.

**The picture is data.** Stages say what to draw; they never touch Unity objects. This keeps drawing order simple, lets tests look at a frame, and holds all graphics code in one class and four shaders.

**Fine art on a small grid.** The rules and layout keep the 640 x 360 grid of the old games, which makes levels quick to build. The picture itself is drawn at 1280 x 720. This gives smooth shading and hair, leaf and stone detail without changing a single rule.

**Own lighting shader.** Each sprite has a colour picture and a normal map. The shader adds one key light, up to 16 lamps, a metallic shine and a rim of light on edges. A second one limits the colours with dithering. It avoids pipeline-specific code. The Built-in pipeline is used for now because it needs no setup. Unity is phasing it out, so a move to URP is expected later and should stay inside `FrameRenderer` and the shaders.

**`Resources` for loading.** It is the simplest thing that works and suits a game of this size. When memory or download size matters, write another `IContentSource` that reads Addressables; nothing else knows where files come from.

## Where things are

```
Assets/Hanuman/
  Resources/        all content, see ADDING_CONTENT.md; Packs holds art packs, see SWAPPING.md
  Scripts/Core/     Data (file formats, checks), Platform (hero, foes, things, tiles), Session (players, menus, saves), Stages, Panels, Effects
  Scripts/Game/     GameRoot, Parts (interfaces), ContentLoader, FrameRenderer, PlayerInput, SoundPlayer, FileProfileStore
  Scripts/Editor/   level editor, swap window, menus, import rules, setup
  Tests/
Tools/ChildModel/     the film-style child Hanuman: bones, poses, drawing (Python, Blender)
Tools/CreatureModels/ the film-style enemies and Anjana: how they move, drawing (Python, Blender)
Tools/SceneryModels/ trees, rocks and earth of the forest: drawing and laying out (Python, Blender)
Tools/HeroModel/      the comic and soft child Hanuman and his poses, drawn into sprites (Python, Blender)
Tools/ArtGenerator/   makes the rest of the current art and sound (Node.js)
Tools/HeadlessTests/  runs the tests without Unity: dotnet test Tools/HeadlessTests
```

Positions in Core are in pixels with y pointing down, like the text maps. Only `FrameRenderer` turns them into Unity's y-up space.

## Tests

In Unity: **Window > General > Test Runner > EditMode**. Without Unity: `dotnet test Tools/HeadlessTests` (needs the .NET SDK).

When you add a level, copy the route idea in `Tests/Robot.cs`: a list of points for the automated player. The test then fails if a later change makes the level impossible.

## Not built yet

| Next | Where it fits |
|---|---|
| Touch controls | another `IInputSource` |
| A shop between levels, as in Gods | a new `Stage`, spending `GameContext.Gems` |
| Boss arenas on foot | a `PlatformStage` subclass, or a `FoeBehaviour` with phases |
| Growing and shrinking | a state in `Hero`, with its own box size and sheet |
| Other languages | texts already live in files; a pack per language can already replace levels and chapters |

## Fonts

The pictures in the `font` and `title` sheets are drawn from VT323 and Yatra One, both under the SIL Open Font License.
