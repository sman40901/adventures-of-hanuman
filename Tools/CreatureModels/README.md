# The creatures of the look "film"

The boar, the vulture, Rahu, Indra and Anjana are 3D models in `ArtSource/enemies` and `ArtSource/anjana`. These scripts make them move and draw the sheets of the game.

```
python -m venv env && env/bin/pip install bpy scipy numpy pillow        (env\Scripts on Windows)
env/bin/python draw.py drawings boar walk_0 walk_1 ... charge_7
env/bin/python pack.py drawings ../../Assets/Hanuman/Resources/Packs/film/Sheets boar
```

Make the `drawings` folder first. `pack.py` needs every frame of a creature: boar `walk_0-7` and `charge_0-7`, vulture `fly_0-7`, rahu `jaw_0-3` and `hurt`, indra `indra`, anjana `walk_0-7`, leopard `walk_0-7` and `run_0-7`, cobra `walk_0-7` and `strike_0-3`.

**A new creature:** put its model in `ArtSource`, write a class in `draw.py` (which parts turn, and how they move in each clip), and add its clips to `pack.py`. No light is painted in; the game lights them.

**Figures of chapters 3 to 7** (`ArtSource/lanka`, `sea`, `people`, `heaven`): their sheets go to `Assets/Hanuman/Resources/Sheets`, because every look uses them. `make.py` made their pictures (Z-Image Turbo) and their models (TRELLIS.2) with a running ComfyUI; the words for each picture are in it.

**A figure on two legs** is a `Biped`: give the joints of its arms and the heights of its hips, knees and hem, then pose it. `('to',(outwards,forwards,up))` points an arm, a forearm or a held weapon. Whatever touches the body only through a hand moves with that hand. `bow()` draws a bowstring and an arrow anew in every frame.

**Indrajit's team** is four figures (`indrajit_chariot`, `indrajit_tiger`, `indrajit_tiger_far`, `indrajit_prince`), drawn alone with the same camera; `join.py` lays them over each other by their depth. `ride_0-3` uses all four, `shoot` takes `ride_1` of the chariot and the tigers, `fallen` only the chariot and the prince.
