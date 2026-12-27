# Menus, players, saved games and powers

All texts and numbers below are in files. Change them, press **F5** in the running game, and they count.

## God mode and other powers: `Resources/Config/powers.json`

```
{ "powers": [
  { "id": "god_mode", "names": ["hanuman"], "damageTaken": 0, "damageDealt": 3,
    "title": "GOD MODE UNLOCKED", "lines": ["{damage}X DAMAGE", "NO DAMAGE TAKEN"],
    "badge": "GOD MODE  {damage}X", "colour": "ffd040", "seconds": 5, "sound": "thunder" } ] }
```

| Field | Meaning |
|---|---|
| `names` | the player names that unlock it; capitals do not matter |
| `damageTaken` | how much of the usual harm reaches Hanuman: 0 none, 1 normal, 2 double |
| `damageDealt` | how many times his usual harm he does |
| `title`, `lines` | the banner; `{damage}` always shows `damageDealt`, `{name}` the player's name |
| `badge` | the small sign at the top while playing; empty for none |
| `colour`, `seconds`, `sound` | how the banner looks, how long it stays, what is heard |

To add another secret name, add another entry to the list. The power is looked up each time a player is chosen, so a change also counts for players who already exist.

The usual harm is set where it belongs: `damage` in `Config/hero.json` (a stone), `damage` in each file in `Foes`, `hazardDamage` in a level (spikes and fire mouths), and `damage` in a `flight` stage. Results are rounded to whole numbers, and anything above 0 costs at least 1.

## Menus: `Resources/Config/menu.json`

Each screen has a title, an optional hint and its lines in order. A line has an `action` and a `text`. Move, rename or remove lines freely. `texts` holds the short messages, `slots` is the number of saves a player can make, and `autosave` switches the automatic save.

| Action | What it does |
|---|---|
| `continue`, `new_game` | newest save, or from the start |
| `open_save`, `save_slots` | opens the save screen; lists the slots in it |
| `open_load`, `load_slots` | the same for loading |
| `players`, `new_player`, `change_player` | lists the players; asks for a new name; opens the list |
| `resume`, `back`, `yes` | goes on playing; one screen back; agrees to a question |
| `main_menu`, `quit` | saves automatically and leaves |

A new action is one class with a name on it:

```
[Named("restart_level")]
public sealed class RestartLevel : MenuAction { protected override void Run(Session s) { s.Close(); s.Game.GoTo(s.Game.Chapter, s.Game.Index); } }
```

## Saved games

Each player has one file in `%USERPROFILE%\AppData\LocalLow\<company>\Hanuman\Profiles`. A save holds the stage, the treasure, fruit and strength, where Hanuman last stood on firm ground, and which doors, levers and items are done. Beaten enemies come back, as they do after resting. A flight goes on from the same distance; the short scenes start again. The game saves by itself at the start of each stage and when the player leaves.

Things are remembered by kind and cell, and stages by kind and level, so old saves keep working when you add levels, enemies or treasure.

A new kind of stage starts from its beginning when loaded, unless it overrides `Remember` and `Restore`. A new thing that is switched for good, like a lever, overrides `On`.
