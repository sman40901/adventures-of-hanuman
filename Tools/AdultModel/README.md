# The adult Hanuman of the look "film"

He is a 3D model, `ArtSource/adult-hanuman/adult_hanuman_v5.glb`; `adult_hanuman_v5_moves.glb` is the same model with his moves inside, for other programs. These scripts give him bones, pose him and draw his sheet.

```
python -m venv env && env/bin/pip install bpy scipy numpy pillow        (env\Scripts on Windows)
env/bin/python rig.py                                                    once: makes bones.blend
env/bin/python draw.py drawings idle_0 run_0 ... kneel                   draws the poses you name
env/bin/python pack.py drawings ../../Assets/Hanuman/Resources/Sheets
```

Make the `drawings` folder first. `pack.py` needs all 37 poses of the child's sheet (`idle` 4, `run` 10, `jump` 1, `fall` 1, `throw` 4, `climb` 4, `hurt` 1, `fly` 4, `spin` 8), each named clip_number, and `kneel`.

- `poses.py`: every pose. Change a pose here.
- `animate.py`: writes the moves into `adult_hanuman_v5_moves.glb`; `check.py` compares them with the poses.
