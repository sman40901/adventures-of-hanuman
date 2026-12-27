# Scenery from 3D models

The forest's trees, plants, rocks and earth are 3D models in `ArtSource/forest`. `draw.py` draws one model (colour, direction and shine, never light) and `forest.py` lays the drawings out as the sheets `forest_tiles` and `forest_trees` and the backdrops `forest_far` and `forest_near`.

```
python -m venv env && env/bin/pip install bpy numpy pillow        (env\Scripts on Windows)
env/bin/python draw.py drawings ../../ArtSource/forest/fern.glb fern 34
env/bin/python forest.py drawings ../../Assets/Hanuman/Resources
```

Make the `drawings` folder first. The top of `forest.py` lists every drawing it needs, with its model and height. The leopard and the cobra are drawn by `Tools/CreatureModels`.

## The shrine and the mountains

The models are in `ArtSource/shrine`. The list of drawings, with height and turn, is at the top of `shrine.py`.

    python draw.py drawings ../../ArtSource/shrine/door.glb door 128
    python shrine.py drawings ../../Assets/Hanuman/Resources/Packs/film

This writes the sheets `shrine_tiles` and `shrine_props` and the backdrops `mountains_far` and `mountains_near` into the art pack `film`. The older looks keep their own shrine.
The swaps of the look `film` in `game.json` bring in the door, levers, water spout and key from `shrine_props`.

`kit.py` holds the helpers that `forest.py` and `shrine.py` share: cutting, tinting, repeating, and laying out sheets and backdrops. Start there for a new place.

- `rocks.py` makes the sheet `rocks`: the mountain top and the cave of chapter 2 (needs numpy, scipy and Pillow).
