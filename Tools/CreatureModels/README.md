# The creatures of the look "film"

The boar, the vulture, Rahu, Indra and Anjana are 3D models in `ArtSource/enemies` and `ArtSource/anjana`. These scripts make them move and draw the sheets of the game.

```
python -m venv env && env/bin/pip install bpy numpy pillow        (env\Scripts on Windows)
env/bin/python draw.py drawings boar walk_0 walk_1 ... charge_7
env/bin/python pack.py drawings ../../Assets/Hanuman/Resources/Packs/film/Sheets boar
```

Make the `drawings` folder first. `pack.py` needs every frame of a creature: boar `walk_0-7` and `charge_0-7`, vulture `fly_0-7`, rahu `jaw_0-3` and `hurt`, indra `indra`, anjana `walk_0-7`, leopard `walk_0-7` and `run_0-7`, cobra `walk_0-7` and `strike_0-3`.

**A new creature:** put its model in `ArtSource`, write a class in `draw.py` (which parts turn, and how they move in each clip), and add its clips to `pack.py`. No light is painted in; the game lights them.
