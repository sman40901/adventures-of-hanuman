"""Draws every pose and writes the sheets the game loads.

    python -m venv env && env/bin/pip install bpy scipy scikit-image pillow      (env\\Scripts on Windows)
    env/bin/python export.py [hero] [closeup] [--soft] [--out folder]

The standard look is the comic one. --soft draws the rounder, softly lit child with his mace into the art pack Packs/soft.

bpy is Blender as a Python package. The poses are in poses.py and his looks in child.py.
"""
import json
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image

import poses

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[1] / "Assets/Hanuman/Resources/Sheets" if len(HERE.parents) > 1 else HERE
SOFT = "--soft" in sys.argv
if SOFT:
    OUT = OUT.parent / "Packs/soft/Sheets"
WORKERS = 4
ORIGIN = {f"face_{i}": (300, 208) for i in range(5)}  # placed by the middle of the head instead of the feet


def jobs(sheet):
    """name -> (pose, size and feet position in pixels, pixels per unit)"""
    if not SOFT:
        if sheet == "hero":
            return {f"{c}_{i}": (dict(p, head=1.5), (320, 320, 160, 240), 1.548 * .87) for c, (_, _, ps) in poses.COMIC.items() for i, p in enumerate(ps)}
        return {f"face_{i}": (dict(poses.close_up(i / 4), head=1.25), (860, 620, 360, 880), 8.6) for i in range(5)}
    if sheet == "hero":  # his head is a touch larger here so that the face reads at game size
        return {f"{c}_{i}": (dict(p, head=1.12), (360, 360, 180, 270), 1.548) for c, (_, _, ps) in poses.CLIPS.items() for i, p in enumerate(ps)}
    return {f"face_{i}": (poses.close_up(i / 4), (860, 620, 360, 950), 10.) for i in range(5)}


def draw(sheet, part, folder):
    import render
    from child import build, comic_style, face_screen
    if not SOFT:
        comic_style()
    render.setup(48 if sheet == "hero" else 20)
    for n, (name, (p, box, scale)) in enumerate(jobs(sheet).items()):
        if n % WORKERS != part:
            continue
        parts = face_screen(build(p), p.get("yaw", 0), p.get("roll", 0), p.get("pivot", 44))
        render.load(parts)
        if SOFT:
            c, s = render.picture(*box, scale)
        elif sheet == "hero":
            c, s = render.comic(parts, *box, scale)
        else:
            c, s = render.comic(parts, *box, scale, line=3.6, inner=2.4, over=2)
        np.savez(f"{folder}/{name}.npz", c=c, s=s)


def pack(name, frames, clips, width=2048):
    """frames: name -> (colour, surface, ox, oy). Trims each frame and lays them out in rows."""
    x = y = row = 0
    place = []
    for n, (c, s, ox, oy) in frames.items():
        ys, xs = np.where(c[..., 3] > 0)
        x0, y0, x1, y1 = (xs.min() & ~1, ys.min() & ~1, (xs.max() + 2) & ~1, (ys.max() + 2) & ~1) if len(xs) else (0, 0, 2, 2)
        w, h = int(x1 - x0), int(y1 - y0)
        if x + w > width:
            x, y, row = 0, y + row + 2, 0
        place.append((c[y0:y1, x0:x1], s[y0:y1, x0:x1], dict(name=n, x=x, y=y, w=w, h=h, ox=int(ox - x0), oy=int(oy - y0))))
        x, row = x + w + 2, max(row, h)
    height = y + row
    for k, suffix in ((0, ""), (1, "_n")):
        im = np.zeros((height, width, 4), np.uint8)
        for q in place:
            f = q[2]
            im[f["y"]:f["y"] + f["h"], f["x"]:f["x"] + f["w"]] = q[k]
        Image.fromarray(im).save(OUT / f"{name}{suffix}.png")
    rows = lambda a: ",\n".join("  " + json.dumps(q) for q in a)
    (OUT / f"{name}.json").write_text(f'{{\n "name": "{name}",\n "lit": true,\n "scale": 2,\n "width": {width},\n "height": {height},\n "frames": [\n{rows(q[2] for q in place)}\n ],\n "clips": [\n{rows(clips)}\n ]\n}}\n')
    print(name, width, height, len(place))


def main(names):
    for sheet in names:
        with tempfile.TemporaryDirectory() as t:
            run = [subprocess.Popen([sys.executable, __file__, "--part", sheet, str(i), t] + ["--soft"] * SOFT, stdout=subprocess.DEVNULL) for i in range(WORKERS)]
            if any([p.wait() for p in run]):
                sys.exit("Drawing failed.")
            frames = {}
            for n, (_, (_, _, *feet), _) in jobs(sheet).items():
                ox, oy = ORIGIN.get(n, feet)
                q = np.load(f"{t}/{n}.npz")
                frames[n] = (q["c"], q["s"], ox, oy)
        if sheet == "hero":
            pack("hero", frames, [dict(name=c, fps=f, loop=l, frames=[f"{c}_{i}" for i in range(len(p))]) for c, (f, l, p) in poses.CLIPS.items()])
        else:  # his arms belong to the body here, so the separate hand of the other looks stays empty
            e = np.zeros((2, 2, 4), np.uint8)
            pack("hanuman_closeup", {**frames, "hand": (e, e, 0, 0)}, [dict(name="face", fps=6, loop=False, frames=list(frames))])


if __name__ == "__main__":
    a = [q for q in sys.argv[1:] if q != "--soft"]
    if a[:1] == ["--part"]:
        draw(a[1], int(a[2]), a[3])
    else:
        if "--out" in a:
            i = a.index("--out")
            OUT = Path(a[i + 1])
            del a[i:i + 2]
        main(a or ["hero", "closeup"])
