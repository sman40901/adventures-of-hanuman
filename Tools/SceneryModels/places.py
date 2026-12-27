"""Makes the skies, the sea and the far city of chapters 3 to 7, and the sheet "props" (jars, books, jewels).
Needs numpy, scipy and Pillow. Run from the project folder: python Tools/SceneryModels/places.py [sky|sea|city|props ...]"""
import json
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter, zoom

RES = 'Assets/Hanuman/Resources/'
rng = np.random.default_rng(11)


def noise(h, w, sy, sx):
    """Soft random hills that repeat sideways, sy and sx pixels wide, between about -2 and 2."""
    n = gaussian_filter(rng.standard_normal((h // 2, w // 2)), (sy / 2, sx / 2), mode=('nearest', 'wrap'))
    return zoom(n / n.std(), 2, order=1, grid_mode=True, mode='grid-wrap').astype(np.float32)


def ramp(y, stops):
    """Colour over height: stops are (place from 0 to 1, colour)."""
    at = [s[0] for s in stops]
    return np.stack([np.interp(y, at, [s[1][c] for s in stops]) for c in range(3)], -1)


def backdrop(name, colour, normal=None, scale=2):
    Image.fromarray(np.clip(colour, 0, 255).astype(np.uint8)).save(RES + f'Backdrops/{name}.png')
    if normal is not None:
        Image.fromarray(np.clip(normal, 0, 255).astype(np.uint8)).save(RES + f'Backdrops/{name}_n.png')
    open(RES + f'Backdrops/{name}.json', 'w').write('{ "scale": %d }\n' % scale)


def relief(height, alpha, shine=20, k=1.0):
    gy, gx = np.gradient(height)
    n = np.dstack([-gx * k, -gy * k, np.ones_like(gx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return np.dstack([n[..., 0] * 127 + 128, n[..., 1] * 127 + 128, np.full(gx.shape, shine), alpha])


def skies():
    h, w = 720, 1280
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    night = ramp(y / h, [(0, (6, 8, 26)), (.5, (16, 24, 62)), (.82, (38, 46, 96)), (1, (70, 66, 118))])
    bank = np.clip(noise(h, w, 16, 120) * .5 + noise(h, w, 6, 50) * .2 - .1, 0, 1)[..., None]
    night = night * (1 - bank * .5) + np.array([46, 50, 92]) * bank * .5
    for i in range(420):
        sx, sy, b = int(rng.integers(2, w - 2)), int(abs(rng.normal(0, h * .38))) % (h - 4), rng.uniform(70, 235)
        night[sy, sx] = np.maximum(night[sy, sx], b)
        if b > 190:
            night[sy - 1:sy + 2, sx] = np.maximum(night[sy - 1:sy + 2, sx], b * .55)
            night[sy, sx - 1:sx + 2] = np.maximum(night[sy, sx - 1:sx + 2], b * .55)
    d = np.hypot(x - 930, y - 150)
    night += np.array([70, 84, 120]) * (np.exp(-d / 95) * .9)[..., None]
    disc = np.clip(54 - d, 0, 1)[..., None]
    face = 226 + noise(h, w, 9, 9)[..., None] * 11
    night = night * (1 - disc) + face * np.array([1, .985, .93]) * disc
    backdrop('sky_night', night)
    day = ramp(y / h, [(0, (44, 96, 168)), (.55, (112, 168, 206)), (.85, (206, 214, 204)), (1, (246, 222, 176))])
    bank = np.clip(noise(h, w, 22, 130) * .6 + noise(h, w, 8, 40) * .3 - .35, 0, 1)[..., None]
    backdrop('sky_day', day * (1 - bank * .7) + np.array([250, 238, 224]) * bank * .7)
    war = ramp(y / h, [(0, (26, 14, 26)), (.45, (74, 30, 38)), (.8, (166, 70, 42)), (1, (226, 126, 60))])
    bank = np.clip(noise(h, w, 24, 110) * .6 + noise(h, w, 9, 36) * .35, 0, 1)[..., None]
    backdrop('sky_war', war * (1 - bank * .72) + np.array([44, 26, 34]) * bank * .72)


def sea():
    """Three rows of waves: far, middle, near. Each repeats sideways."""
    for name, h, crest, deep, foam, size in (('sea_far', 260, (70, 116, 146), (26, 58, 96), .25, 46), ('sea_near', 220, (52, 118, 140), (10, 34, 66), .7, 92)):
        w = 1920
        y, x = np.mgrid[0:h, 0:w].astype(np.float32)
        px = x / w * 2 * np.pi
        lip = 26 + (np.sin(px * round(1500 / size)) * .5 + np.sin(px * round(900 / size) + 1) * .7 + np.sin(px * round(3100 / size) + 2) * .25) * size * .09
        depth = np.clip((y - lip) / (h - 40), 0, 1)
        streak = noise(h, w, 2.4 + size * .02, size * .55)
        c = ramp(depth, [(0, crest), (.3, tuple((a * 2 + b) / 3 for a, b in zip(crest, deep))), (1, deep)])
        c = c * (1 + np.clip(streak, -2, 2)[..., None] * .13)
        edge = np.clip(1 - np.abs(y - lip - 3) / 4, 0, 1) * np.clip(noise(h, w, 2, 26) * .5 + .5, 0, 1)
        white = np.clip(edge + np.clip(streak * noise(h, w, 2, 18) - 1.7, 0, 1) * (1 - depth), 0, 1)[..., None] * foam
        c = c * (1 - white) + np.array([226, 244, 246]) * white
        alpha = np.clip(y - lip, 0, 1) * 255
        backdrop(name, np.dstack([c, alpha]), relief(gaussian_filter(streak * 3 + np.sin((y - lip) / 9) * 2, 1), alpha, 120))


def city():
    """Lanka on its hill by night: golden walls, towers and domes with lit windows."""
    w, h, s = 1920, 620, 2
    im = Image.new('RGBA', (w * s, h * s))
    glow = Image.new('L', (w * s, h * s))
    for row, (n, low, tone) in enumerate(((26, 330, .46), (22, 420, .68), (18, 520, .95))):
        layer = Image.new('RGBA', im.size)
        d, g = ImageDraw.Draw(layer), ImageDraw.Draw(glow)
        for i in range(n):
            cx, bw = (i + rng.uniform(.2, .8)) * w / n, rng.uniform(34, 74) * (1 + row * .22)
            hill = 90 * np.cos((cx / w - .5) * 2 * np.pi)
            top = low - hill - rng.uniform(40, 170) * (1.15 - row * .2)
            wall = tuple(int(v * tone * rng.uniform(.88, 1.08)) for v in (206, 146, 62))
            dark, light = tuple(int(v * .6) for v in wall), tuple(min(255, int(v * 1.3)) for v in wall)
            for off in (-w, 0, w):
                x0, x1 = (cx + off - bw / 2) * s, (cx + off + bw / 2) * s
                if x1 < 0 or x0 > w * s:
                    continue
                t = top * s
                d.rectangle((x0, t, x1, h * s), fill=wall + (255,))
                d.rectangle((x0 + (x1 - x0) * .72, t, x1, h * s), fill=dark + (255,))
                for k in range(4):
                    ly = t + (18 + k * 56) * s
                    d.rectangle((x0 - 3 * s, ly, x1 + 3 * s, ly + 5 * s), fill=light + (255,))
                if i % 3 == 0:
                    for k in range(5):
                        r = (x1 - x0) / 2 * (1 - k * .19)
                        d.rectangle(((x0 + x1) / 2 - r, t - (k + 1) * 13 * s, (x0 + x1) / 2 + r, t - k * 13 * s), fill=(wall if k % 2 else light) + (255,))
                    tip = t - 65 * s
                else:
                    r = (x1 - x0) / 2
                    d.ellipse((x0 + 2, t - r * 1.15, x1 - 2, t + r * .9), fill=light + (255,))
                    d.ellipse((x0 + r * .5, t - r * 1.0, x1 - 2, t + r * .8), fill=wall + (255,))
                    tip = t - r * 1.15
                d.polygon((((x0 + x1) / 2 - 5 * s, tip), ((x0 + x1) / 2 + 5 * s, tip), ((x0 + x1) / 2, tip - 26 * s)), fill=light + (255,))
                for wy in range(int(t / s) + 34, h, 28):
                    for q in range(max(1, int(bw // 20))):
                        if (i * 7 + wy // 28 * 5 + q * 3) % 5 > 1:
                            continue
                        wx = x0 + (10 + q * 19) * s
                        box = (wx, wy * s, wx + 7 * s, (wy + 13) * s)
                        d.rounded_rectangle(box, 3 * s, fill=(255, 214, 120, 255))
                        g.rectangle(box, fill=150)
        im.alpha_composite(layer)
    im, glow = im.resize((w, h), Image.LANCZOS), glow.resize((w, h), Image.LANCZOS)
    a = np.asarray(im).astype(np.float32)
    halo = np.asarray(glow.filter(ImageFilter.GaussianBlur(9))).astype(np.float32)[..., None] / 255
    haze = np.clip((np.mgrid[0:h, 0:w][0] - h + 250) / 250, 0, 1)[..., None]
    c = a[..., :3] * (1 + noise(h, w, 5, 5)[..., None] * .05) + np.array([255, 170, 70]) * halo * 1.3
    c = c * (1 - haze * .62) + np.array([40, 34, 74]) * haze * .62
    backdrop('lanka_far', np.dstack([c, a[..., 3]]), relief(gaussian_filter(a[..., :3].mean(-1) / 26, 1), a[..., 3], 90))


def props():
    """Small things: drawn large, made smaller, and given a rounded surface for the light."""
    S, K = 8, 4       # drawn S times finer than the sheet, which has K pixels per game pixel
    made = {}

    def art(name, w, h, paint):
        im = Image.new('RGBA', (w * K * S, h * K * S))
        paint(ImageDraw.Draw(im), K * S)
        made[name] = im.resize((w * K, h * K), Image.LANCZOS)

    def box(d, u, *v, **k):
        d.rectangle([q * u for q in v], **k)

    def jar(d, u, body, band):
        d.ellipse([3 * u, 9 * u, 25 * u, 31 * u], fill=body)
        d.ellipse([16 * u, 11 * u, 25 * u, 30 * u], fill=tuple(int(c * .74) for c in body))
        d.ellipse([7 * u, 12 * u, 12 * u, 20 * u], fill=tuple(min(255, int(c * 1.22)) for c in body))
        box(d, u, 9, 5, 19, 11, fill=body)
        d.rounded_rectangle([7 * u, 3 * u, 21 * u, 6.5 * u], 1.6 * u, fill=band)
        d.arc([3 * u, 5 * u, 25 * u, 27 * u], 25, 155, fill=band, width=int(1.6 * u))
        for i in range(5):
            d.ellipse([(6.4 + i * 3.6) * u, 22 * u, (7.9 + i * 3.6) * u, 23.5 * u], fill=band)

    def shards(d, u, body):
        for i, (x, y, r, a) in enumerate(((5, 27, 5, 0), (12, 28, 6, 40), (20, 27, 5, 80), (25, 29, 3, 10), (2, 30, 3, 60))):
            p = [(x + r * np.cos(np.radians(a + q)), min(31, y + r * .7 * np.sin(np.radians(a + q)))) for q in (0, 95, 170, 250)]
            d.polygon([(px * u, py * u) for px, py in p], fill=tuple(int(c * (.72 + i * .09)) for c in body))

    clay, brass = (176, 92, 52), (214, 164, 70)
    art('jar', 28, 32, lambda d, u: jar(d, u, clay, (236, 214, 170)))
    art('jar_broken', 30, 32, lambda d, u: shards(d, u, clay))
    art('pot', 28, 32, lambda d, u: jar(d, u, brass, (250, 226, 150)))
    art('pot_broken', 30, 32, lambda d, u: shards(d, u, brass))

    def altar(d, u):
        for i, (a, b) in enumerate(((0, 40), (4, 36), (8, 32))):
            c = (150 - i * 14, 84 - i * 8, 58 - i * 6)
            box(d, u, a, 26 - i * 6, b, 32 - i * 6, fill=c)
            box(d, u, a, 26 - i * 6, b, 27.4 - i * 6, fill=tuple(int(v * 1.35) for v in c))
        for i in range(6):
            d.line([(10 + i * 3.6) * u, 14 * u, (15 + i * 2) * u, 7 * u], fill=(94, 60, 38), width=int(2 * u))

    art('altar', 40, 32, altar)
    art('altar_broken', 40, 32, lambda d, u: [box(d, u, x, y, x + w, y + 6, fill=(150 - i * 10, 84 - i * 6, 58)) for i, (x, y, w) in enumerate(((0, 26, 15), (17, 26, 12), (31, 25, 9), (8, 20, 11)))])

    def robe(d, u, whole):
        if whole:
            for x in (3, 35):
                box(d, u, x, 2, x + 2.4, 40, fill=(112, 76, 48))
            d.line([3 * u, 5 * u, 37 * u, 5 * u], fill=(206, 186, 150), width=int(u))
        n = 7
        for i in range(n):
            c = (222, 122 - i % 2 * 24, 44)
            if whole:
                box(d, u, 7 + i * 3.8, 5, 11 + i * 3.8, 27 + i % 3 * 1.6, fill=c)
            else:
                d.ellipse([(1 + i * 5) * u, (33 + i % 2 * 2) * u, (11 + i * 5) * u, 40 * u], fill=c)

    art('robe', 40, 40, lambda d, u: robe(d, u, True))
    art('robe_broken', 40, 40, lambda d, u: robe(d, u, False))

    def ring(d, u):
        d.ellipse([2 * u, 5 * u, 16 * u, 19 * u], outline=(246, 196, 70), width=int(2.6 * u))
        d.ellipse([5.5 * u, u, 12.5 * u, 8 * u], fill=(255, 222, 120))
        d.ellipse([7 * u, 2.4 * u, 11 * u, 6.4 * u], fill=(200, 40, 50))

    def jewel(d, u):
        d.polygon([(10 * u, u), (18 * u, 8 * u), (10 * u, 22 * u), (2 * u, 8 * u)], fill=(120, 220, 250))
        d.polygon([(10 * u, u), (18 * u, 8 * u), (10 * u, 9 * u)], fill=(214, 250, 255))
        d.polygon([(10 * u, 9 * u), (18 * u, 8 * u), (10 * u, 22 * u)], fill=(66, 160, 214))
        for i in range(6):
            a = np.pi + i * np.pi / 5
            d.ellipse([(10 + 9 * np.cos(a) - 1.4) * u, (9 + 8 * np.sin(a) - 1.4) * u, (10 + 9 * np.cos(a) + 1.4) * u, (9 + 8 * np.sin(a) + 1.4) * u], fill=(250, 220, 130))

    def pearls(d, u):
        for i in range(17):
            a = np.pi * i / 16
            x, y, r = 15 - 13 * np.cos(a), 3 + 14 * np.sin(a), 1.3 + np.sin(a) * .7
            d.ellipse([(x - r) * u, (y - r) * u, (x + r) * u, (y + r) * u], fill=(240, 236, 226))
            d.ellipse([(x - r * .6) * u, (y - r * .7) * u, x * u, y * u], fill=(255, 255, 255))

    art('ring', 18, 20, ring)
    art('jewel', 20, 23, jewel)
    art('pearls', 30, 20, pearls)

    def herb(d, u):
        for i in range(9):
            a = np.radians(-160 + i * 17.5)
            tip = (16 + 15 * np.cos(a), 28 + 24 * np.sin(a))
            m = (16 + 8 * np.cos(a - .2), 28 + 14 * np.sin(a - .2))
            d.line([16 * u, 31 * u, m[0] * u, m[1] * u, tip[0] * u, tip[1] * u], fill=(70, 170, 90), width=int(1.8 * u))
            d.ellipse([(tip[0] - 2) * u, (tip[1] - 2) * u, (tip[0] + 2) * u, (tip[1] + 2) * u], fill=(170, 255, 200))

    art('herb', 32, 32, herb)

    def banner(d, u):
        box(d, u, 2, 0, 4.4, 72, fill=(120, 84, 50))
        d.polygon([(4.4 * u, 3 * u), (32 * u, 8 * u), (24 * u, 15 * u), (32 * u, 23 * u), (4.4 * u, 27 * u)], fill=(226, 110, 36))
        d.ellipse([10 * u, 10 * u, 20 * u, 20 * u], fill=(255, 214, 110))

    art('banner', 34, 72, banner)
    W, x, y, row, frames = 512, 0, 0, 0, []
    for name, im in sorted(made.items(), key=lambda q: -q[1].height):
        if x + im.width > W:
            x, y, row = 0, y + row + 4, 0
        frames.append({'name': name, 'x': x, 'y': y, 'w': im.width, 'h': im.height, 'ox': im.width // 2, 'oy': im.height - 2 if name not in ('ring', 'jewel', 'pearls') else im.height // 2})
        x, row = x + im.width + 4, max(row, im.height)
    H = y + row
    sheet, nor = Image.new('RGBA', (W, H)), Image.new('RGBA', (W, H))
    for f in frames:
        a = np.asarray(made[f['name']]).astype(np.float32)
        body = gaussian_filter(a[..., 3] / 255, 5) * 22 + gaussian_filter(a[..., :3].mean(-1), 1.2) / 40
        sheet.paste(made[f['name']], (f['x'], f['y']))
        nor.paste(Image.fromarray(relief(body, a[..., 3], 90, .9).clip(0, 255).astype(np.uint8)), (f['x'], f['y']))
    sheet.save(RES + 'Sheets/props.png')
    nor.save(RES + 'Sheets/props_n.png')
    json.dump({'name': 'props', 'lit': True, 'scale': K, 'width': W, 'height': H, 'frames': frames, 'clips': []}, open(RES + 'Sheets/props.json', 'w'), indent=1)


for what in sys.argv[1:] or ('sky', 'sea', 'city', 'props'):
    {'sky': skies, 'sea': sea, 'city': city, 'props': props}[what]()
