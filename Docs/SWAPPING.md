# Swapping things

Anything in the game can be exchanged for something else. Most swaps need no code.

## In Unity: Hanuman > Swap

The window lists every sheet, picture, backdrop, sound, music track, level and enemy. Choose what each one should be replaced with. Changes are saved at once. In the running game, press **F5** to see them.

At the top you choose the **look** of the whole game and the **status panel**.

## Which way to use

| You want to | Do this |
|---|---|
| Repaint something | Put a file with the same name in an art pack (see below) |
| Use another thing that is already there | Pick it in the Swap window |
| Change the look of the whole game | Pick another look, or press **F2** while playing |
| Change one level only | Set `tileset`, `backdrop`, `effects` or an enemy in that level's file |
| Change how something behaves | Write one class with a name on it (see below) |

## Looks and art packs

An art pack is a folder in `Resources/Packs`. It has the same subfolders as `Resources`. A file in it replaces the base file with the same name, and everything it does not hold stays as it was.

```
Resources/Sheets/hero.png                   the base art
Resources/Packs/painted/Sheets/hero.png     used instead when the look "painted" is on
Resources/Packs/painted/Audio/Sfx/jump.wav  packs can hold sounds, levels and enemies too
```

1. **Hanuman > Swap > New look** makes a look and an empty pack.
2. Choose that look under "Swaps below count for", then press **Repaint** next to a sheet. You get a copy in the pack.
3. Paint over the `.png`. Keep the layout and you never have to touch the `.json`. The picture may also be 2 or 4 times as large in both directions.

The game comes with five looks: `film` (the one that is on: Hanuman as a small monkey child, with his mother and the enemies, all drawn from real 3D models at twice the detail), `new` (fine art, with Hanuman as a small child in a comic style), `soft` (the same, with a rounder, softly lit child who carries a mace), `strong` (the same, with the earlier, muscular Hanuman) and `classic` (the first, chunkier art). They are described in `Config/game.json`:

```
{ "look": "film", "panel": "stone",
  "looks": [
    { "name": "film", "packs": ["film"], "pixels": 4, "colours": 128, "rim": 1 },
    { "name": "new", "packs": [], "pixels": 2, "colours": 48, "rim": 1 },
    { "name": "classic", "packs": ["classic"], "pixels": 1, "colours": 22, "rim": 0, "effects": false } ],
  "swaps": [ { "kind": "picture", "from": "items/gem", "to": "items/ruby" } ] }
```

`pixels` is how many drawn pixels make one game pixel, `colours` how many steps each colour has, `rim` how bright the light around outlines is. A look can also have its own `panel` and `swaps`.

## Parts with a name

These parts are chosen by a word in a file. To add one, write a class with `[Named("word")]`; the word then works.

| Part | Base class | Where the word goes | Ready to use |
|---|---|---|---|
| Status panel | `Panel` | `panel` in `Config/game.json` | `stone`, `slim` |
| Air and light | `Effect` | `effects` in a level or stage | `dust`, `embers`, `mist`, `shafts`, `foreground` |
| Boss of a flight | `FlightBoss` | `boss` in a `flight` stage | `rahu`, `airavata` |
| Enemy behaviour | `FoeBehaviour` | `behaviour` in an enemy file | `patroller`, `charger`, `swooper`, `thrower` |
| Thing in a level | `Entity` | `type` in a level | see ADDING_CONTENT.md |
| Menu line | `MenuAction` | `action` in `Config/menu.json` | see MENUS_AND_SAVES.md |
| Kind of stage | `Stage` | `type` in a chapter | `title`, `story`, `platform`, `leap`, `flight`, `sun`, `thunderbolt`, `fall`, `stillness`, `cave`, `end` |

## Graphics, sound and controls

Four parts talk to the outside world. Each is behind an interface, in `Scripts/Game/Parts.cs` or, for saves, `Scripts/Core/Session/ProfileData.cs`:

| Interface | Standard part | A swap could be |
|---|---|---|
| `IFrameView` | `FrameRenderer` | a URP renderer |
| `ISoundOutput` | `SoundPlayer` | FMOD or Wwise |
| `IInputSource` | `PlayerInput` | touch controls, the new Input System |
| `IProfileStore` | `FileProfileStore` | Steam Cloud saves |

Write a component with the interface and drop it on the **Hanuman** object in the scene. The game then uses it instead of the standard one. Files can come from somewhere else in the same way, through `IContentSource`.

## When a swap is wrong

The Swap window and **Hanuman > Check all content** say what is missing, for example that the new sheet has no `charge` clip. The game does not stop for it.
