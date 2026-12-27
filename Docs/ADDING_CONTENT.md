# Adding things

Everything the game uses is a file in `Assets/Hanuman/Resources`. The game finds files by folder, so there is no list to update. Put a file in, press F5 in the running game or press Play, and it is there.

| To add | Put this | In |
|---|---|---|
| A level | a `.json`, or use **Hanuman > New level** | `Levels` |
| An enemy | a `.json`, or use **Hanuman > New enemy** | `Foes` |
| A sprite sheet | a `.png` | `Sheets` |
| A sky or background layer | a `.png` | `Backdrops` |
| A sound effect | a `.wav` or `.ogg` | `Audio/Sfx` |
| A music track | a `.wav` or `.ogg` | `Audio/Music` |
| A chapter | a `.json`, or use **Hanuman > New chapter** | `Chapters` |

**Hanuman > Check all content** reads every file and reports mistakes in plain words, such as a door that nothing opens.

## A level

1. **Hanuman > New level**, and give it a name. The level editor opens with a floor, an enemy and an exit already there.
2. Paint tiles, back walls and things. Right click erases.
3. **Play this level** starts the game in it.
4. **Add to chapter** puts it in the last chapter's running order.

A level file is also easy to read and edit as text:

```
"tiles": [
  "#            #",
  "#   ===  H   #",
  "#        H ^^#",
  "##############"
]
```

`#` stone, `H` ladder, `=` plank you can jump up through, `^` spikes, space for air. In `back`, `1` is shrine wall and `2` is rock. Edges, grass, ledges and shadows draw themselves from the neighbouring cells.

Things you can place, each at a cell `x, y` counted from the top left:

| Type | What it does | Fields it uses |
|---|---|---|
| `gem`, `ruby`, `mango` | treasure and food | `text` |
| `key` | a carried item | `id`, `sprite`, `text` |
| `lever` | opens barriers | `id`, `text` |
| `barrier` | a stone door | `needs`: the id of a lever or key; `text`: shown while shut |
| `firemouth` | spits fire | `a`: 1 to face right |
| `torch` | lights the area | |
| `decor` | a picture from the tileset | `sprite`, such as `window` or `column_4`, or from any sheet as `sheet/name`, such as `forest_trees/banyan` |
| `sign` | shows a message nearby | `text` |
| `checkpoint` | where he wakes after resting | |
| `person` | speaks in the intro, then walks off | `sprite`: a sheet with a `walk` clip |
| `exit` | ends the level | |
| any enemy name | the enemy | `a`, `b`: the columns it walks between |

**Air and light.** `"effects": ["mist", "shafts", "dust", "foreground"]` adds drifting mist, sunbeams through every window, dust and dark leaves close to the eye. `embers` adds rising sparks. For a forest, `beams` adds broad sunbeams and `leaves` adds falling leaves. `"light"` sets the daylight of a level and `"spikeText"` what is said when he lands on spikes; see `kadali_forest.json`.

## An enemy

**Hanuman > New enemy** makes a file that already works, with borrowed pictures. Then change the numbers:

```
{ "id": "wolf", "sheet": "wolf", "behaviour": "charger", "hp": 2, "walkSpeed": 40, "attackSpeed": 170, "sight": 220 }
```

| Behaviour | What it does |
|---|---|
| `patroller` | walks to and fro |
| `charger` | sees Hanuman, warns, then charges |
| `swooper` | hovers, dives and flies home; `"steals": true` makes it take treasure |
| `striker` | slides slowly, rises when he is near, then darts forward |
| `thrower` | walks and throws; `projectile` names a clip in the `fx` sheet |
| `archer` | walks and shoots straight at Hanuman, on either side; `shots` and `fan` make a spread of arrows |
| `champion` | a great fighter: rushes, shoots if `shots` is more than 0, and leaps if `leaps` is true, resting after each |

`"boss": true` shows its strength in the panel. `"overlooks": true` means it does not notice Hanuman while he is small. `size` and `tint` make a new enemy out of a sheet that is already there. With `downClip` it stays lying where it fell.

## Art

**The easy way.** Name the picture `wolf@64x48.png`. It is cut into 64 x 48 cells: the first row is the clip `walk`, the second `attack`, the third `hurt`. Creatures face right and stand on the bottom edge of the cell.

For finer art add how many picture pixels make one game pixel: `wolf@128x96@2.png` is the same size on screen as `wolf@64x48.png`, with twice the detail.

**The full way.** Put `wolf.json` next to `wolf.png`, with a name, a rectangle and an anchor for each picture, and clips with their speed. Numbers count pixels of the picture, and `scale` says how many of them make one game pixel. Every sheet in the folder is an example.

**Light.** To make torches shape a sprite, right click it and choose **Hanuman > Make normal map**. This writes `wolf_n.png`. You can also paint one yourself: red is right, green is down, blue is shine. A sprite without one still works, but looks flatter.

**Size.** The game view is 640 x 360 game pixels and one cell is 32 x 32. Hanuman is about 70 tall. The current art has 2 picture pixels per game pixel. For a backdrop, add `@2` to the name, or a `.json` next to it with `{ "scale": 2 }`. Import settings for pixel art are applied automatically.

**A new look for levels.** Copy `shrine_tiles.png`, `shrine_tiles_n.png` and `shrine_tiles.json` under a new name, set `name` in the `.json`, repaint, and set `"tileset"` in the level.

**The generated art.** The current art and sounds are made by the scripts in `Tools/ArtGenerator`, except the child Hanuman. He is a 3D model in `Tools/HeroModel`: `child.py` holds his looks, `poses.py` his poses, and `export.py` draws them into the `hero` and `hanuman_closeup` sheets. To give him a new move, add a clip to `poses.py` and run `export.py`. To replace it with hand-made art, use an art pack ([SWAPPING.md](SWAPPING.md)). Running the generator overwrites the base files and the packs `soft`, `strong` and `classic`, but never your own packs. The film-style child, which is the one switched on, comes from `ArtSource/child-hanuman` and `Tools/ChildModel`, the enemies and Anjana of that look from `Tools/CreatureModels`, and the forest from `Tools/SceneryModels`; see the README in each.

## A chapter

A chapter is a list of stages, played in order. Chapters play in file name order: `01_...`, `02_...`.

```
{ "id": "thunderbolt", "title": "The thunderbolt", "stages": [
  { "type": "story", "music": "wonder", "lines": ["Indra raises his hand.", "The sky splits."] },
  { "type": "platform", "level": "cave_of_the_wind", "music": "shrine" }
] }
```

Stage types: `title`, `story`, `platform`, `leap`, `flight`, `sun`, `thunderbolt`, `fall`, `stillness`, `cave`, `scene`, `gifts`, `lesson`, `end`. Stages without a level can also set `sky`, `layers` and `effects`, and a `flight` can set `boss`.

`02_thunderbolt.json` shows the newer ones. All its words are in `lines` and `text`, so they can be changed there. A `flight` with `"sun": false` goes through a storm without heat, and `"ahead": "rahu/jaw_2"` names a picture that flees in front of him. `length` is the time of a `flight` or `fall` in seconds, `difficulty` how fast hazards come, `damage` what a hit costs, and `goal` how many breaths a `stillness` stage asks for. In `end`, the second line is the orange one.

**A story scene** (`scene`) needs no code. `lines` are said one after the other. `actors` stand in it: `sheet` (or `"hero"`), `image` (a clip or a picture), `x`, `y`, `from` and `until` (the lines between which he is there), and `toX`, `toY`, `time` to make him walk. `cues` play a sound or music, or flash or shake, when a line begins. `ground` names a tileset. `06_lanka.json` has many examples.

**The gifts** (`gifts`): each entry has the god's `text`, what is said `after`, the `hazard` that rains down and its `colour`. **The lesson** (`lesson`): `goal` is the number of verses.

**A flight** can also set `hazards` (`fire`, `spark`, `storm`, `orb`, `arrow`), `carry` (a picture he carries, such as the mountain of herbs) and `"boss": "none"`.

## Several Hanumans

`Config/hero.json` is the child. Every file in `Heroes` is another Hanuman with his own sheet, strength, speed and damage. A chapter or a single stage chooses one with `"hero": "adult"`. `shrinks` lets DOWN make him small, `burning` sets his tail alight, and `rider` puts someone on his shoulders.

## More for levels

- `waves`: groups of enemies that come one after the other, once Hanuman has passed column `waveFrom`. When all are beaten the signal `waves` is given.
- `exit` with `needs`: stays shut until that signal is given, by a lever, an enemy with that `id`, a group, or `waves`; `text` is said until then.
- `breakable` and `house`: things that count together by their `id`. `friend`: someone who stands there and speaks. `lamp`: a light without a torch.
- `tint` colours the tileset, so that one tileset serves several places. `heroLight` gives Hanuman a light of his own in dark levels.
- A backdrop layer can set `dark`, from 0 to 1, to stay behind the people.

## Vayu's help

When the player gets nowhere new for two minutes, or falls four times in one place, Vayu gives a hint and blows the way. After five minutes he says exactly what to do, and again every minute. The clock stands still while nobody touches a key. All of this, and the words he builds sentences from, is in `Config/help.json`; `"first": 0` turns him off.

- **A level** has its `way`: the places to pass, in order. `x` is the column, `row` the row of the floor there, and `how` is empty to walk or jump, `up` or `down` for a ladder, `lever`, `crawl` or `fight`. `hint` is what he says to someone stuck before that place. The exact sentence and the wind are made from the places themselves. The tests walk the same way, so a wrong one is found at once.
- **Other stages** have `hints`: first the hint, then exactly what to do.

A new kind of stage overrides `Whereabouts`, which says how far the player has got.

## Bodies

Boxes follow the body that is drawn, without hair, tail and weapons. Hanuman's is `tall` and `halfWidth` in his file. An enemy has a middle, `centerY`, and two boxes given as half sizes: `hitW` and `hitH` for what stones hit, `touchW` and `touchH` for how near Hanuman's middle may come. A bigger `touchH` makes an enemy harder to jump over.

## New rules, in code

Only a new kind of rule needs code, and it is one class with a name on it:

```
[Named("sleeper")]
public sealed class Sleeper : FoeBehaviour
{
    public override void Step(Foe e, PlatformStage w, float dt) { if (MathX.Abs(w.Hero.X - e.X) < 80) e.X += e.Dir * 200 * dt; }
}
```

`"behaviour": "sleeper"` now works in any enemy file. The same is true for `Entity` (things in levels, where the name also appears in the level editor) and `Stage` (new kinds of play, such as a boss arena). Status panels, effects and flight bosses work the same way: see [SWAPPING.md](SWAPPING.md).
