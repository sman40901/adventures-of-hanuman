# The child Hanuman of the look "film"

He is a 3D model, `ArtSource/child-hanuman/child_hanuman_v4.glb`. These scripts give him bones, pose him and draw the two sheets of the game.

```
python -m venv env && env/bin/pip install bpy scipy numpy pillow        (env\Scripts on Windows)
env/bin/python draw.py drawings idle_0 idle_1 run_0 ... face_4          draws the poses you name
env/bin/python pack.py drawings ../../Assets/Hanuman/Resources/Packs/film/Sheets
```

Make the `drawings` folder first. `pack.py` needs all 37 poses (`idle` 4, `run` 10, `jump` 1, `fall` 1, `throw` 4, `climb` 4, `hurt` 1, `fly` 4, `spin` 8) and `face_0` to `face_4`, each named clip_number.

- `poses.py`: bones and poses. Change a pose here.
- `mouth.py`: opens his mouth for the close-up with the sun.
- `draw.py`: draws colour, direction and shine. No light is painted in; the game lights him.
- `pack.py`: trims the drawings and writes the sheets.

`asleep.py` makes the sheet `hanuman_asleep`, the hurt child with closed eyes, from the standing picture of the `hero` sheet. Run it again after changing that picture.
