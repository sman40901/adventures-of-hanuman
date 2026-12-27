# Hanuman

A 2D action platformer about the whole life of Hanuman, in the spirit of the Bitmap Brothers' Gods. All seven chapters are playable from the title screen to the end: 1 "The sun fruit", 2 "The thunderbolt", 3 "The gifts of the gods", 4 "The curse", 5 "The Sun's student", 6 "Rama and the leap to Lanka" and 7 "The war and after".

## Open it

1. In Unity Hub, install **Unity 6.3 LTS** (this project names 6000.3.26f1; any 6000.3 version should do).
2. In Unity Hub choose **Add > Add project from disk** and pick this folder.
3. The first time it opens, the project builds its scene by itself. Press **Play**.

## Play

| | Keyboard | Gamepad |
|---|---|---|
| Run, climb, fly | Arrows or WASD | Left stick |
| Jump | Space | A |
| Throw a stone, spin in the air | X, J or Enter | X |
| Be as small as a cat (grown Hanuman) | hold Down | hold the stick down |
| Pause menu: save, load, quit | P or Esc | Start |
| In menus | Arrows, Enter; Esc goes back | Left stick, A; B goes back |
| Sound on or off | M | |

While testing: **F5** loads all files again and restarts the stage. **F2** changes the look of the whole game. **Page Down** and **Page Up** move between stages.

## Make the Windows game

**Hanuman > Build Windows game** makes `Builds/Windows/Hanuman.exe`. Players need the whole `Windows` folder, not only the `.exe`. **Build Windows test version** makes the same game with the testing keys above still working. Close either with Alt+F4.

## Read next

- [Docs/ADDING_CONTENT.md](Docs/ADDING_CONTENT.md): how to add levels, enemies, art, sounds and chapters
- [Docs/SWAPPING.md](Docs/SWAPPING.md): how to exchange any picture, sound, look or module
- [Docs/MENUS_AND_SAVES.md](Docs/MENUS_AND_SAVES.md): menus, players, saved games and god mode, and where to change their texts and numbers
- [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md): how the software is designed, and why
