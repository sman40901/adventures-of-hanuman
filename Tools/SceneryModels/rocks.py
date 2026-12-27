"""Makes the sheet "rocks": the mountain top the child falls on and the cave of the wind, cut in natural shapes from the cave rock of the film shrine tiles.
Needs numpy, scipy and Pillow. Run from the project folder: python Tools/SceneryModels/rocks.py"""
import json
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt, gaussian_filter, gaussian_filter1d, map_coordinates

RES = 'Assets/Hanuman/Resources/'
TILES = RES + 'Packs/film/Sheets/shrine_tiles'
K, W = 3, 640                      # picture pixels per game pixel, width of the view
SUMMIT_H, CAVE_H = 140, 316
rng = np.random.default_rng(7)


def rock(suffix):
    """The 4 x 4 cave tiles put together: a piece of rock that repeats."""
    info, src = json.load(open(TILES + '.json')), Image.open(TILES + suffix + '.png').convert('RGBA')
    out = Image.new('RGBA', (512, 512))
    for f in info['frames']:
        if f['name'].startswith('cave_'):
            out.paste(src.crop((f['x'], f['y'], f['x'] + f['w'], f['y'] + f['h'])), (int(f['name'][5]) * 128, int(f['name'][6]) * 128))
    return np.asarray(out).astype(np.float32)[..., :3]


def plain(c):
    """The rock without its orange and white specks, which would show that it repeats."""
    odd = ((c[..., 0] - c[..., 2] > 48) | (c.mean(-1) > 112)).astype(np.float32)
    odd = np.clip(gaussian_filter(odd, 5, mode='wrap') * 5, 0, 1)[..., None]
    keep = gaussian_filter(1 - odd, (22, 22, 0), mode='wrap')
    calm = gaussian_filter(c * (1 - odd), (22, 22, 0), mode='wrap') / np.maximum(keep, 1e-3)
    return c * (1 - odd) + (calm + (c.mean(-1, keepdims=True) - gaussian_filter(c.mean(-1), 6, mode='wrap')[..., None]) * .5) * odd


def smooth(h, w, size):
    """Soft random hills between about -2 and 2, "size" pixels wide."""
    step = max(1, size // 5)
    n = gaussian_filter(rng.standard_normal((h // step + 2, w // step + 2)), size / step, mode='wrap')
    return map_coordinates(n / n.std(), np.mgrid[0:h, 0:w] / float(step), order=1, mode='nearest').astype(np.float32)


def line(size, amount):
    n = gaussian_filter1d(rng.standard_normal(W * K), size * K, mode='wrap')
    return n / n.std() * amount


def cover(h, w):
    """Colour and direction of the rock without a visible repeat: bent, and mixed from two places."""
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    bx, by = smooth(h, w, 90) * 26, smooth(h, w, 90) * 26
    mix = np.clip(smooth(h, w, 70) * 2.2 + .5, 0, 1)[..., None]
    take = lambda a, dx, dy: np.dstack([map_coordinates(a[..., c], [(y + by + dy) * .85, (x + bx + dx) * .85], order=1, mode='grid-wrap') for c in range(3)])
    c, n = plain(rock('')), rock('_n')
    return take(c, 0, 0) * mix + take(c, 233, 307) * (1 - mix), take(n, 0, 0) * mix + take(n, 233, 307) * (1 - mix)


def finish(mask, snow=None, bright=1.35):
    """Rounds the edges, so that light catches them, and darkens the rock away from them."""
    h, w = mask.shape
    colour, normal = cover(h, w)
    far = distance_transform_edt(np.pad(mask, ((0, 1), (1, 1)), mode='edge'))[:h, 1:-1] if not mask.all() else np.zeros((h, w))
    bumps = smooth(h, w, 26) * 5 + smooth(h, w, 9) * 1.6
    gy, gx = np.gradient(gaussian_filter(np.sqrt(np.minimum(far, 60) * 60) * .75 + bumps, 2))
    nx, ny = (normal[..., 0] - 128) / 127 * .7 - gx * .8, (normal[..., 1] - 128) / 127 * .7 - gy * .8
    size = np.maximum(1, np.hypot(nx, ny) / .92)
    shade = bright * (1.12 - .5 * np.clip(far / (95 * K), 0, 1)) * (1 + np.clip(smooth(h, w, 34), -2, 2) * .07)
    colour = colour * shade[..., None]
    shine = np.full((h, w), 40, np.float32)
    if snow is not None:
        s = snow[..., None]
        colour = colour * (1 - s) + np.array([206, 190, 204], np.float32) * s
        shine += snow * 50
    alpha = np.clip(gaussian_filter(mask.astype(np.float32), .7) * 2 - .5, 0, 1) * 255 if not mask.all() else np.full((h, w), 255)
    art = np.dstack([np.clip(colour, 0, 255), alpha]).astype(np.uint8)
    nor = np.dstack([128 + nx / size * 127, 128 + ny / size * 127, shine, np.full((h, w), 255)]).clip(0, 255).astype(np.uint8)
    return art, nor


x = np.arange(W * K) / K
away = np.abs(x - 320)

# The summit: level where he lies, then falling away in broken steps.
top = 14 + 96 * np.clip((away - 78) / 242, 0, 1) ** 1.15 + (line(16, 7) + line(5, 2.5)) * np.clip((away - 60) / 50, 0, 1) + line(3, .7)
yy = np.mgrid[0:SUMMIT_H * K, 0:W * K][0] / K
drift = 5 + 9 * np.clip((away - 95) / 60, 0, 1) + line(9, 4)
patches = smooth(SUMMIT_H * K, W * K, 40)
snow = np.clip((drift + patches * 5 - (yy - top)) / 1.6, 0, 1) * np.clip((away - 58 + patches * 14) / 9, 0, 1)
summit = finish(yy > top, snow)

# The cave: a roof with hanging stones, walls that lean in, and a floor.
roof = 44 + 120 * np.clip((away - 205) / 115, 0, 1) ** 1.6 + line(20, 9) + line(6, 3)
floor = 252 - 74 * np.clip((away - 175) / 145, 0, 1) ** 1.5 + (line(14, 5) + line(5, 1.6)) * np.clip((away - 62) / 40, 0, 1) + line(3, .5)
for cx, long, wide in ((92, 62, 15), (131, 38, 10), (178, 74, 13), (207, 30, 8), (262, 34, 9), (377, 26, 8), (419, 66, 13), (446, 36, 9), (503, 58, 14), (548, 40, 11)):
    roof = roof + long * np.clip(1 - np.abs(x - cx - line(4, .8)) / wide, 0, 1) ** 1.5
for cx, long, wide in ((118, 34, 13), (166, 20, 9), (214, 13, 8), (441, 16, 9), (486, 40, 14), (529, 22, 10)):
    floor = floor - long * np.clip(1 - np.abs(x - cx) / wide, 0, 1) ** 1.4
yy = np.mgrid[0:CAVE_H * K, 0:W * K][0] / K
cave = finish((yy < roof) | (yy > floor), bright=1.5)
back = finish(np.ones((CAVE_H * K, W * K), bool), bright=1)

parts, frames, y = (('summit', summit, 14), ('cave', cave, 0), ('back', back, 0)), [], 0
for name, (art, _), oy in parts:
    frames.append({'name': name, 'x': 0, 'y': y, 'w': W * K, 'h': art.shape[0], 'ox': 0, 'oy': oy * K})
    y += art.shape[0] + 2
for i, end in enumerate(('', '_n')):
    sheet = Image.new('RGBA', (W * K, y))
    for f, p in zip(frames, parts):
        sheet.paste(Image.fromarray(p[1][i]), (0, f['y']))
    sheet.save(RES + 'Sheets/rocks' + end + '.png')
json.dump({'name': 'rocks', 'lit': True, 'scale': K, 'width': W * K, 'height': y, 'frames': frames, 'clips': []}, open(RES + 'Sheets/rocks.json', 'w'), indent=1)
