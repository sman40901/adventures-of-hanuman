"""Hanuman as a small child, built from a pose. See poses.py for the poses and render.py for the pictures."""
import functools
import numpy as np
from scipy.spatial import cKDTree
from shapes import *

COMIC = False  # the comic style: bolder shapes, plain bands instead of beads

lin = lambda h: tuple(((int(h[i:i + 2], 16) / 255 + .055) / 1.055) ** 2.4 for i in (0, 2, 4))  # picture colour to light
SKIN, PINK, WARM, MOUTH = map(np.array, (lin("f0c39a"), lin("d9735c"), lin("d98a58"), lin("5a1418")))
TAN, INK, PLUM = map(np.array, (lin("f6b57e"), lin("2a0c14"), lin("2e1a26")))  # comic skin, lines and hair
RED, REDD, GOLD, HAIR = map(np.array, (lin("c41220"), lin("8c0a1c"), lin("f0b030"), lin("352b28")))
paint = lambda v, c: np.tile(np.asarray(c, np.float32), (len(v), 1))
mix = lambda a, b, k: a + (b - a) * np.clip(k, 0, 1)[:, None]
soft = lambda d, r: np.exp(-(d / r) ** 2)


def zoom(shape, centre, k):
    """The same solid, k times as large, grown from a point."""
    f, lo, hi = shape
    return lambda p: f(centre + (p - centre) / k) * k, centre + (lo - centre) * k, centre + (hi - centre) * k


def part(mesh, colour, material):
    v, f = mesh
    return v, f, paint(v, colour) if np.ndim(colour) == 1 else colour, material


def comic_style():
    """Switches the whole model to the comic style."""
    global COMIC, SKIN, HAIR
    COMIC, SKIN, HAIR = True, TAN, PLUM


# ---------- head ----------
def head_steps(m):
    drop = m * 2.6
    s = [(ball((0, 1, 75), (11.7, 12, 13)), 1), (ball((0, -1.2, 67.2 - drop * .3), (11.5, 10.6, 7.3 + drop * .3)), 5), (ball((0, -5.5, 63 - drop), (7.6, 6, 3.2)), 4)]
    s += [(ball((x, -9.3, 65.3 - drop * .1), (4.6, 3.1, 3)), 3) for x in (-2.7, 2.7)]
    s += [(ball((x * 5.7, -13.4, 71.3), (4.4, 3.2, 3.6)), 2, "cut") for x in (-1, 1)]
    s += [(ball((0, -10.4, 70.3), (1.3, 1.7, 2.6)), 2), (ball((0, -12.4, 68.7), (1.35, .8, .55)), .7), (ball((0, -12.5, 68.1), (.6, .7, .7)), .5)]
    for x in (-1, 1):
        t = rot("y", x * .16) @ rot("z", x * .5)
        s += [(ball((x * 12.6, 1.4, 69.8), (1.3, 2.9, 4.1), t), 1), (ball((x * 13.4, .4, 70), (.9, 1.8, 2.9), t), .6, "cut")]
    if m > .05:
        s += [(ball((0, -12, 62.7 - m * 1.9), (2.1 + m * 1.7, 5, .5 + m * 2.5)), .5, "cut")]
    else:
        lip = curve([(x, -12.3 + abs(x) ** 2.2 * .045, 63.1 + x * x * .05) for x in (-4.6, -3.4, -1.8, 0, 1.8, 3.4, 4.6)], 15)
        s += [(limb(a, b, .12, .12), .5, "cut") for a, b in zip(lip, lip[1:])] + [(ball((0, -11.3, 62.2), (2.2, .9, .6)), 1)]
    return s


def surface(v, x, z):
    """How far forward (-y) the face reaches at x, z."""
    w = v[v[:, 1] < 0]
    d = np.hypot(w[:, 0] - x, w[:, 2] - z)
    near = np.argsort(d)[:6]
    return float(w[near, 1].mean())


def lock(pts, w, k=.42, n=22, out=None, phase=0., groove=.085):
    p = curve(pts, n)
    t = np.linspace(0, 1, n)
    prof = np.minimum(1, .45 + t * 2.6) * np.clip((1 - t) * 1.9, .05, 1) ** .8
    c = V(0, 2, 73)
    up = unit(p - c) if out is None else out
    return tube(p, up, w * prof, w * k * prof, 28, groove, 9, phase)


def on_scalp(az, el, lift):
    """A point above the skull: az is measured from the brow round to his left, el is the height."""
    a, e = np.radians(az), np.radians(el)
    r = V(12.4, 12.8, 14.2) + lift
    return V(np.sin(a) * np.cos(e), -np.cos(a) * np.cos(e), np.sin(e)) * r + V(0, 1.4, 75)


@functools.lru_cache(4)
def head(m, blow, phase):
    """Everything that turns with the head. m opens the mouth, blow (0..1) lets the hair stream back."""
    P = []
    v, f = solid(head_steps(m), .2)
    x, y, z = v.T
    c = paint(v, SKIN)
    front = np.clip(-y / 6, 0, 1)
    ax = np.abs(x)
    c = mix(c, WARM, front * .55 * soft(np.hypot((ax - 5.4) / 1.25, z - 71.6), 4.4))  # warm round the eyes
    c = mix(c, WARM, front * .4 * soft(np.hypot(x / .8, z - 70), 3.4))
    c = mix(c, PINK, front * .35 * soft(np.hypot(ax - 7.4, z - 66.3), 2.9))
    c = mix(c, PINK, (y < -11.6) * 1.0 * soft(np.hypot(x / (.5 + np.clip(z - 67.2, 0, 1.6) * .75), z - 68.4), 1.05))  # nose
    c = mix(c, PINK, front * .75 * soft(x / (.55 + np.clip(67.6 - z, 0, 5) * .22), 1) * (z < 68) * (z > 63.2))  # the fold from nose to lip
    lipz = 63.1 + x * x * .05
    if COMIC:  # flat skin, a drawn nose and a lopsided smile
        lipz = 63.2 + np.abs(x) ** 1.8 * .05 + x * -.13
        c = paint(v, SKIN)
        c = mix(c, PINK, (y < -11.4) * .8 * (np.hypot(x / (.6 + np.clip(z - 67.2, 0, 1.6) * .8), z - 68.4) < 1.15))
        c = mix(c, INK, front * (np.abs(x) < .16) * (z < 67.4) * (z > 66.2) * .7)
    if m > .05:
        q = np.hypot(x / (2.6 + m * 1.7), (z - 62.7 + m * 1.9) / (1 + m * 2.5))
        c = mix(c, INK, (y < -5) * (q < 1.07) * .9) if COMIC else mix(c, PINK, (y < -5) * .8 * soft(np.maximum(q - .95, 0), .16))
        c = mix(c, MOUTH, (q < (1. if COMIC else .98)) * (COMIC | (y > np.minimum(-9.6 + (z - 63) * -.12, -8.6))) * (y < -4))
    else:
        if COMIC:
            c = mix(c, INK, front * (np.abs(z - lipz) < .34 * np.clip((x + 5.6) / 5, .25, 1)) * (x > -4.4) * (x < 5) * .9)
            c = mix(c, PINK, front * (np.abs(z - 61.6) < .22) * (ax < 1.3) * .8)
        c = mix(c, PINK, (not COMIC) * front * .8 * soft((z - lipz + .35) / 1., .62) * np.clip((5.6 - ax) / 2, 0, 1))
        c = mix(c, np.array(lin("9c4038")), (not COMIC) * front * .75 * soft(z - lipz, .17) * np.clip((5.2 - ax) / 1.5, 0, 1))
    c = mix(c, PINK, (ax > 11.9) * .75 * soft(np.hypot(y - .2, (z - 70) / 1.5), 2.2))  # inside the ears
    P.append((v, f, c, "skin"))
    if m > .05:
        P += [part(orb((0, -8.2, 61.2 - m * 3), (1.6 + m, 2.6, .7 + m * .7)), lin("d8605a"), "skin"), part(orb((0, -9.7, 62.7 + m * .35), (1.6 + m * 1.1, 1.2, .45 + m * .25)), (.95, .92, .86), "eye")]
    for s in (-1, 1):  # eyes
        o = V(s * 5.7, -9, 71.2)
        e = orb(o, (3.65, 2.5, 3.05), 110)
        ex, ey, ez = (e[0] - o).T
        ix = ex + s * .3
        r = np.hypot(ix, ez * .97 + .1)
        c = paint(e[0], (.93, .93, .93))
        c = mix(c, np.array(lin("9a8280")), np.clip((ez - .9) / 1.6, 0, 1) * .6)
        iris = mix(paint(e[0], lin("3a1604")), np.array(lin("ffc02c")), np.clip(.3 - ez * .45, 0, 1))
        on = ey < 0
        for rr, col in ((2.62, np.array(lin("1a0c08"))), (2.34, iris), (1.68, np.array(lin("050406")))):
            c = np.where((on & (r < rr))[:, None], col, c)
        P.append((*e, c.astype(np.float32), "eye"))
        for hx, hz, hr in ((-.55, 1.15, .5), (.9, -1.1, .2)):
            P.append(part(orb(o + V(-s * .3 + hx, -2.5 * np.sqrt(max(0, 1 - ((hx - s * .3) / 3.65) ** 2 - (hz / 3.05) ** 2)), hz), (hr, .14, hr * 1.1), 14), (1, 1, 1), "glow"))
        rim = lambda a0, a1, k, n: np.stack([o + V(np.cos(a) * 3.62 * k * s, -2.5 * np.sqrt(max(.05, 1 - k * k * .93)) - .35, np.sin(a) * 3.1 * k) for a in np.linspace(a0, a1, n)])
        a = rim(2.85, .12, .93, 24)  # upper lashes, thickest at the outer corner
        a = np.vstack([a, a[-1] + V(s * .9, .5, .25)])
        t = np.linspace(0, 1, len(a))
        P.append(part(tube(a, (0, -1, 0), .16 + .42 * np.sin(np.minimum(t * 1.12, 1) * 2.7), .3, 10), lin("120a0a"), "matte"))
        if COMIC:  # a heavy upper lid
            P.append(part(tube(a[2:-1], (0, -1, 0), np.interp(np.linspace(0, 1, len(a) - 3), [0, .5, 1], [.45, .8, 1.]), .5, 10), INK, "matte"))
        a = rim(-2.95, -.15, .95, 20)
        if not COMIC:
            P.append(part(tube(a, (0, -1, 0), .13, .2, 8), lin("7a4030"), "matte"))
        b = [(2.5, 75.5), (4, 75.95), (6, 76.1), (8, 75.7), (9.7, 74.5)]  # brows
        if COMIC:
            b = [(1.9, 75), (3.8, 75.8), (6, 76.7), (8.3, 76.7), (10.1, 75.2)]
            if m > .05:  # wide-eyed
                b = [(2.1, 76.4), (3.9, 77.1), (6, 77.4), (8.3, 76.9), (10.1, 75.4)]
        a = curve([(s * bx, surface(v, s * bx, bz) - .05, bz) for bx, bz in b], 24)
        t = np.linspace(0, 1, 24)
        P.append(part(tube(a, (0, -1, 0), (1.05 if COMIC else .55) * np.minimum(1, .8 + t * 2) * np.clip((1 - t) * 1.7, .12, 1), .34, 12), lin("1c1210"), "matte"))
        ear = V(s * 13.1, -.4, 65.8)  # ear ring: a short chain and a ball
        P.append(part(beads([ear + V(s * .1 * i, 0, -.75 * i) for i in range(4)] + [ear + V(s * .4, 0, -4)], [.36] * 4 + [1.15]), GOLD, "gold"))
    # tilak: a white U with a red flame
    put = lambda q, off=-.02: np.array([(a, surface(v, a, b) + off, b) for a, b in q], np.float32)
    P.append(part(tube(curve(put([(-1.65, 80.6), (-1.6, 78.4), (-1.35, 76.6), (0, 75.7), (1.35, 76.6), (1.6, 78.4), (1.65, 80.6)]), 40), (0, -1, 0), .36, .2, 10), (.95, .93, .9), "matte"))
    P.append(part(tube(curve(put([(0, 79.2), (0, 77.9), (0, 77), (0, 76.7)]), 14), (0, -1, 0), np.interp(np.linspace(0, 1, 14), [0, .7, 1], [.05, .62, .1]), .24, 12), lin("e01010"), "matte"))
    P += hair(blow, phase)
    return P


def hair(blow, phase):
    """Wavy hair in thick locks: combed up from the brow, over and past the temples, and curling out below the ears."""
    P, rng = [], np.random.default_rng(4)
    cap = [(ball((0, 3.4, 77), (13.3, 11.8, 13.9)), 1), (ball((0, 6, 68), (11.5, 7.5, 9)), 4)]
    cap += [(ball((0, -13, 69), (14, 11.2, 12.2)), 1, "cut")] + [(ball((x * 13.4, .8, 69), (3.6, 5, 5.2)), 1, "cut") for x in (-1, 1)]
    P.append(part(solid(cap, .4), HAIR * (1 if COMIC else .6), "hair"))
    sway = lambda i: np.sin(phase + i * 1.3) * (.4 + blow)

    def S(az, el, k):  # a point on the outside of the hair: az from the brow round to his left, el the height
        a, e = np.radians(az), np.radians(el)
        return V(np.sin(a) * np.cos(e) * 14.6, -np.cos(a) * np.cos(e) * 13.4, np.sin(e) * 14.6) * k + V(0, 2.4, 77)

    def add(pts, w, k=.42, tone=1.):
        p = np.array(pts, np.float32)
        p[1:] += rng.normal(0, .22, p[1:].shape)
        if COMIC:  # few, thick, smooth locks
            v, f = lock(p, w * 1.5, k * 1.1, 26, groove=0)
            c = np.tile(HAIR.astype(np.float32), (26, 28, 1))
            for i in range(3, 16):  # one brush stroke of light along each lock
                r = 1.6 * np.sin((i - 2) / 14 * np.pi)
                c[i, max(0, round(9 - r)):round(9 + r) + 1] = lin("6b4660")
            P.append((v, f, c.reshape(-1, 3), "hair"))
            return
        v, f = lock(p, w, k, 26, phase=rng.uniform(0, 6))
        strand = .55 + 1.1 * rng.random(28) ** 2
        c = np.tile(strand[None, :, None], (26, 1, 1)) * np.linspace(1.15, .85, 26)[:, None, None]
        P.append((v, f, (c.reshape(-1, 1) * HAIR * tone * rng.uniform(.8, 1.4)).astype(np.float32), "hair"))
    line = curve([(0, 81.2), (2.4, 82.5), (5.4, 82.6), (8.2, 81), (10.2, 78.4), (11.3, 75.2)], 11)
    for s, n in ((1, 1.), (-1, .6)):
        for i, (x, z) in enumerate(line):
            if COMIC and i % 2:
                continue
            u = i / 10
            y = 1 - 12 * np.sqrt(max(.02, 1 - (x / 11.8) ** 2 - ((z - 75) / 13) ** 2))
            r = V(s * x, y + .5, z)
            az = np.degrees(np.arctan2(x, 2.4 - y))
            lift = 1 + (.17 if COMIC else .07) * n * (1 - u)
            add([r, r * .35 + S(s * (az + 3), 27 - u * 14, lift) * .65, S(s * (az + 14), 40 - u * 27, lift + .03), S(s * (az * .6 + 50), 29 - u * 27, lift + .02), S(s * (88 + u * 14), 7 - u * 15, 1.03), S(s * (102 + u * 16), -6 - u * 14, 1.05 + (i % 3) * .05)], 2.5 - u * .5)
    for i in range(0, 8, 2 if COMIC else 1):  # over the crown, combed from his right to his left
        q = i / 7
        b = 8 + q * 120
        add([S(-b - 6, 34 + q * 8, .95), S(-b, 52, 1.), S(-b + 22 + q * 20, 72, 1.02), S(66 + q * 50, 68 - q * 6, 1.03), S(76 + q * 56, 46, 1.03), S(84 + q * 60, 22, 1.05 + (i % 3) * .03)], 2.9)
    for s in (1, -1):
        for i in range(6):  # back of the head
            a0 = s * (84 + i * 18)
            add([S(a0, 58, .97), S(a0 + s * 4, 40, 1.03), S(a0 + s * 8, 16, 1.04), S(a0 + s * 6, -8, 1.02), S(a0, -30, 1. + .05 * (i % 2))], 3.2)
        for i in range(0, 12, 2 if COMIC else 1):  # neck length, behind the ears, tips curling out
            q = i / 11
            a = np.radians(80 + q * 100)
            o = V(s * np.sin(a), .25 - np.cos(a), 0)
            c = V(0, 4.4, 0) + o * V(12.2, 8, 1)
            tip, out = 63.4 - (i * 5 % 4) * 1.5 - q * 1.5, 2.2 + (i * 7 % 3) * 1.3
            back = V(0, blow * 6, blow * 3)
            sw = V(sway(i) * .5, 0, sway(i) * .25)
            add([c + V(0, 0, 73.5), c + o * .9 + V(0, 0, 69.5) + back * .1, c + o * .5 + V(0, 0, 65.5) + back * .45, c + o * (out * .45) + V(0, 0, tip) + back * .85 + sw, c + o * (out + 1.6) + V(0, 0, tip + (1.4 if i % 2 else -.7)) + back * 1.2 + sw * 2], 2.9, .5, .85)
        for i, (z, r) in enumerate(((74.5, 5), (68.5, 6))):  # loose curls that break the outline
            c = V(s * 13.3, 4 + i, z)
            add([c, c + V(s * 1.6, -.4, -1), c + V(s * r * .7, blow * 2, -2.2 + sway(i) * .2), c + V(s * r, blow * 4, -1.4 + sway(i) * .4)], 1.3, .55)
    return P


# ---------- mace ----------
@functools.lru_cache(1)
def mace():
    """Golden gada along z, gripped at the origin."""
    I = np.eye(3, dtype=np.float32)
    g = [(-9.6, 0, 0), (-9.6, 4, 0), (-9.1, 4.3, 0), (-8.6, 4, 0), (-8, 2.6, 0), (-7, 1.5, 0), (-5.6, 1, 0), (-4, 1.25, 0), (-3, 1.7, 0), (-2, 1.2, 0), (0, 1.1, 0), (2, 1.2, 0), (2.8, 1.9, 0), (3.4, 2.4, 0), (3.9, 1.7, 0), (4.4, 2.2, .3), (5.4, 4, 1), (7, 5, 1), (8.6, 5, 1), (10.2, 4.1, 1), (11.4, 2.4, .5), (11.9, 1.7, 0), (12.4, 2.1, 0), (12.9, 1.6, 0), (13.8, 1.7, 0), (14.6, 1.1, 0), (15.8, .15, 0)]
    return [part(lathe(g, I, (0, 0, 0), 64, .13), GOLD, "gold"), part(beads(ring((0, 0, 7.8), (0, 0, 1), 5.4, n=18), .5), GOLD, "gold"), part(beads(ring((0, 0, 3.4), (0, 0, 1), 2.4, n=14), .4), GOLD, "gold"), part(beads(ring((0, 0, -8.6), (0, 0, 1), 4, n=22), .34), GOLD, "gold")]


def move(parts, m, o):
    return [(v @ m.T + o, f, c, k) for v, f, c, k in parts]


def grip(at, axis):
    z = unit(axis)
    x = unit(np.cross(V(.1, 1, .05), z))
    return move(mace(), np.stack([x, np.cross(z, x), z], 1), at)


# ---------- body ----------
def bend(a, b, l1, l2, pole):
    """Elbow or knee position for a two-bone limb from a reaching to b."""
    d = b - a
    n = min(np.linalg.norm(d), (l1 + l2) * .999)
    d = unit(d)
    k = (l1 * l1 - l2 * l2 + n * n) / (2 * n)
    p = unit(pole - d * (pole @ d))
    return a + d * k + p * np.sqrt(max(l1 * l1 - k * k, 0)), a + d * n


def swing(t, out=0., s=1):
    """Direction for an angle t from hanging down (positive is forward), turned outwards by out."""
    return V(s * np.sin(out), -np.sin(t) * np.cos(out), -np.cos(t) * np.cos(out))


def build(p):
    """All parts of the child in pose p, standing on z = 0 and looking towards -y."""
    g = p.get
    broad = 1.8 if COMIC else 0
    bob, lean, twist = g("bob", 0), g("lean", 0), g("twist", 0)
    P, hip = [], V(0, 0, 33 + bob)
    R = rot("x", lean) @ rot("z", twist)
    T = lambda x, y, z: R @ V(x, y, z - 33) + hip
    # torso
    t = [(ball(T(0, .3, 51), (9.6 + broad, 6.6 + broad * .4, 7.6), R), 1), (ball(T(0, -.4, 43), (9.6 - broad * .5, 7.4 - broad * .4, 8), R), 4), (limb(T(0, .4, 54), T(0, .3, 62), 4.3, 4), 3)]
    t += [(ball(T(s * 4, -4.2, 52.6), (4, 2.6, 3), R), 2.5) for s in (-1, 1)]
    t += [(ball(T(0, -7.9, 42.2), (.6, .9, .7), R), .7, "cut")]
    arms = []
    for s, key in ((1, "left"), (-1, "right")):
        a = T(s * (8.7 + broad), .4, 54.6)
        q = g(key, {})
        l1, l2 = q.get("reach", 1) * 9.2, q.get("reach", 1) * 8.6
        if "hand" in q:
            h = T(*q["hand"])
            e, h = bend(a, h, l1, l2, R @ V(*q.get("pole", (s, .3, -1))))
        else:
            e = a + R @ swing(q["up"], q.get("out", .3), s) * l1
            h = e + R @ swing(q["fore"], q.get("in", -.05), s) * l2
        t += [(ball(a, (3.8, 3.7, 3.9)), 2.5), (limb(a, a + (e - a) * .4, 3.5, 3.35), 1.5)]
        arms.append((s, a, e, h, q))
    v, f = solid(t, .4)
    x, y, z = ((v - hip) @ R).T
    c = paint(v, SKIN)
    for s in (-1, 1):
        c = mix(c, PINK, (y < -3) * .55 * soft(np.hypot(x - s * 4.6, z - 18.6), .75))
    P.append((v, f, c, "skin"))
    for s, a, e, h, q in arms:
        P += arm(s, a, e, h, q, R)
    # legs
    hips, D = [], []
    for s, key in ((1, "leg_l"), (-1, "leg_r")):
        th, sh, *o = g(key, (0, 0))
        o = o[0] if o else .04
        a = V(s * 4.9, 0, 33 + bob)
        k = a + swing(th, o, s) * 13
        n = k + swing(sh, 0, s) * 12
        tilt = sh * .8 + g("foot", 0)
        P += leg(s, a, k, n, tilt)
        hips.append(a)
        D.append(unit(k - a))
    P += cloth(T, R, hip, hips, D, g("wind", 0.), g("phase", 0.), g("sash", 1), g("sash_side", 0))
    P += tail(T, p)
    # chains round the neck
    c = curve([T(*q) for q in ((-4.8, 2.5, 60), (-5.6, -3.2, 57), (-3.2, -7.1, 54), (0, -8, 52.2), (3.2, -7.1, 54), (5.6, -3.2, 57), (4.8, 2.5, 60))], 34)
    P.append(part(chain(c, .55), GOLD, "gold"))
    P.append(part(orb(T(0, -8.2, 51.4), (1.25, .7, 1.4), 16), GOLD, "gold"))
    c = curve([T(*q) for q in ((-5.2, 2, 59.5), (-7, -3.6, 55.5), (-5, -7.4, 49), (0, -8.8, 44.8), (5, -7.4, 49), (7, -3.6, 55.5), (5.2, 2, 59.5))], 54)
    if not COMIC:
        P.append(part(chain(c, .5), GOLD, "gold"))
    # head
    n = T(0, .4, 59)
    H = rot("z", g("look", 0)) @ rot("x", lean * .35 + g("nod", 0)) @ rot("y", g("tip", 0))
    H = H * g("head", 1)
    P += move(head(round(g("mouth", 0), 2), round(g("blow", 0), 2), round(g("phase", 0), 3)), H, n - H @ V(0, .4, 59))
    if g("mace"):
        c, ax = g("mace")
        P += grip(T(*c), R @ V(*ax))
    return P


def face_screen(parts, yaw=0., roll=0., pivot=44.):
    """Turn him to his right on screen by yaw (0 looks at us, pi/2 is a side view), then roll him clockwise."""
    M, o = rot("y", roll), V(0, 0, pivot)
    return move(move(parts, rot("z", yaw), V(0, 0, 0)), M, o - M @ o)


def band(pts, r):
    """Jewellery round a limb: a string of beads, or one plain band in the comic style."""
    if not COMIC:
        return beads(pts, r)
    pts = np.vstack([pts, pts[:1]])
    return tube(pts, unit(pts - pts[:-1].mean(0)), r * 1.25, r * 1.25, 10)


def chain(pts, r):
    return tube(pts, (0, -1, .3), r * 1.1, r * 1.1, 10) if COMIC else beads(pts, r)


def arm(s, a, e, h, q, R):
    P, d = [], unit(h - e)
    palm = unit(R @ V(*q.get("palm", (-s, 0, 0))))
    palm = unit(palm - d * (palm @ d))
    side = np.cross(d, palm) * s  # towards the thumb
    if q.get("flip"):
        side = -side
    k = q.get("curl", .5)
    M = np.stack([side, palm, d], 1)
    st = [(ball(a, (3.8, 3.7, 3.9)), 1), (limb(a, e, 3.5, 3.1), 2), (limb(e, h, 3.1, 2.15), 1.5), (ball(e + d * 2.4, (3.9, 3.9, 4.2) if COMIC else (3.2, 3.2, 3.8)), 2), (ball(h + d * 2.2, (2.5, 1.5, 2.5), M), 1.2)]
    n0 = len(st) - 1
    for i in range(4):
        b = h + d * (3.8 - abs(i - 1.4) * .25) + side * (1.75 - i * 1.17)
        d1 = unit(d * np.cos(k) + palm * np.sin(k))
        d2 = unit(d * np.cos(k * 2.3) + palm * np.sin(k * 2.3))
        L = (1.8, 2.05, 1.95, 1.5)[i]
        st += [(limb(b, b + d1 * L, .72, .7), .3), (limb(b + d1 * L, b + d1 * L + d2 * L * .85, .7, .6), .2)]
    b = h + d * 1.1 + side * 1.9 + palm * .3
    d1 = unit(d * .75 + side * (.8 - k * .4) + palm * (.2 + k * .5))
    st += [(limb(b, b + d1 * 1.9, .95, .8), .5), (limb(b + d1 * 1.9, b + d1 * 1.9 + unit(d + palm * k) * 1.4, .8, .65), .3)]
    if COMIC:  # big hands
        st = st[:n0] + [(zoom(q0, h, 1.55), k0 * 1.55) for q0, k0 in st[n0:]] + [(limb(e, h, 3.3, 2.7), 1.5)]
    v, f = solid(st, .3)
    c = mix(paint(v, SKIN), PINK, .3 * soft(np.maximum(4.9 - (v - h) @ d, 0), 1.4) * ((v - h) @ d > 1))
    P.append((v, f, c, "skin"))
    w = h - d * .3
    P.append(part(band(ring(w, d, 2.75 if not COMIC else 3, n=20), .58 if not COMIC else 1), GOLD, "gold"))
    u = unit(e - a)
    w = a + u * 5
    P.append(part(tube(np.vstack([ring(w, u, 3.6, n=30)] * 2)[:31], u, .55 if not COMIC else 1.1, .3 if not COMIC else .8, 10), GOLD, "gold"))
    o = unit(V(s, -.7, 0) @ R.T)
    o = unit(o - u * (o @ u))
    if not COMIC:
        P.append(part(beads(np.vstack([ring(w - u * 1.1, u, 3.68, n=22), ring(w + u * 1.1, u, 3.68, n=22)]), .33), GOLD, "gold"))
    cr = np.cross(u, o)
    if not COMIC:
        P.append(part(beads([w + o * 3.8, w + o * 3.6 - u * 1.7, w + o * 3.5 - u * 3, w + o * 3.6 - u * 1 + cr * 1.5, w + o * 3.6 - u * 1 - cr * 1.5, w + o * 3.6 + u * 1.4], [1.3, 1, .6, .85, .85, .8]), GOLD, "gold"))
    if q.get("holds") == "stone":
        P.append(part(solid([(ball(h + d * 5 + palm * 2.5, (5.2, 4.6, 4.8)), 1), (ball(h + d * 6.6 + palm * 4 + side * 1.5, (3.4, 3.4, 3)), .8)], .4), lin("8088a0"), "stone"))
    if q.get("holds") == "mace":
        P += grip(h + d * 3.2 + palm * 1.6, R @ V(*q["axis"]))
    return P


def leg(s, a, k, n, tilt):
    P, d = [], unit(n - k)
    F = rot("x", -tilt)
    fw, dn = F @ V(s * .12, -1, 0), F @ V(0, 0, -1)
    st = [(limb(a, k, 5.9, 4.7), 1), (limb(k, n, 4.8, 3), 2.5), (ball(k + d * 3.6 - np.cross(d, V(1, 0, 0)) * -.9, (4.6, 4.7, 5.6)), 2.5), (ball(n + dn * 4.4 - fw * .6, (2.9, 3, 2.8)), 2), (limb(n + dn * 4 + fw * .5, n + dn * 5.9 + fw * 5, 2.6, 1.7), 1.5)]
    st += [(ball(n + dn * 6 + fw * 4.2, (3.3, 2.6, 1.6)), 1)]
    for i in range(5):
        x = (i - 1.9) * 1.28 * s
        r = (1.12, .82, .78, .74, .7)[i]
        b = n + dn * (7.75 - r) + fw * (5.7 - max(0, i - 1) * .45) + V(x, 0, 0)
        st.append((limb(b, b + fw * 1.4, r, r * .95), .35))
    v, f = solid(st, .33)
    q = (v - n) @ fw
    P.append((v, f, mix(paint(v, SKIN), PINK, .3 * np.clip((q - 5.2) / 2, 0, 1)), "skin"))
    P.append(part(band(ring(n + d * .3, d, 3.7, n=24), .55 if not COMIC else .9), GOLD, "gold"))
    return P


def ribbon(path, up, half, folds, phase, trim, wave=.55):
    """A strip of cloth with folds along it and a gold hem."""
    n, m = len(path), 33
    if COMIC:
        folds, wave = folds * .6, wave * .8
    t = unit(np.gradient(path, axis=0))
    side = unit(np.cross(t, np.broadcast_to(up, path.shape)))
    nr = np.cross(side, t)
    u = np.linspace(-1, 1, m)
    k = np.linspace(0, 1, n)[:, None]
    half = np.asarray(half)[:, None]
    deep = np.sin(u[None] * folds * np.pi + phase + k * 1.5) * wave * (.35 + half * .28)
    v = path[:, None] + side[:, None] * (u[None] * half)[..., None] + nr[:, None] * deep[..., None]
    v += t[:, None] * (np.cos(u[None] * folds * np.pi + phase) * .35 * k)[..., None]
    f = grid_faces(n, m, False)
    L = np.linalg.norm(np.diff(path, axis=0), axis=1).sum()
    e = (1 - k) * L * np.ones((1, m))
    c = np.where(((e > .45) & (e < 1.7))[..., None], GOLD * (.75 + .25 * np.sign(np.sin(u * 38)))[None, :, None], RED[None, None]).reshape(-1, 3)
    v = v.reshape(-1, 3)
    back = np.repeat(nr, m, 0) * .22
    return np.vstack([v, v - back]), np.vstack([f, f[:, ::-1] + len(v)]), np.vstack([c, c]).astype(np.float32), "cloth"


def cloth(T, R, hip, hips, D, wind, phase, sash, side):
    st = [(drum(T(0, 0, 40.4), T(0, 0, 33), 9.4, 10.2), 1.), (ball(hip + V(0, .3, -1), (10.4, 8.8, 5)), 3)]
    ln = 9.4
    for a, d in zip(hips, D):
        st.append((drum(a - d * 1, a + d * ln, 6.1, 6.7), 3.4))
    v, f = solid(st, .33)
    # folds fan out from the knot at the front
    n = np.zeros_like(v)
    tri = v[f]
    fn = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])
    for i in range(3):
        np.add.at(n, f[:, i], fn)
    n = unit(n)
    if (n * (v - v.mean(0))).sum() < 0:
        n = -n
    n = unit(n[cKDTree(v).query(v, 16)[1]].sum(1))  # evens out normals of tiny triangles
    q = (v - hip) @ R
    a = np.arctan2(q[:, 2] - 4, np.abs(q[:, 0]) + 1.5)
    r = np.hypot(q[:, 0], q[:, 2] - 4)
    fold = np.sin(a * (9 if COMIC else 15) + np.abs(q[:, 0]) * .12 + (q[:, 0] > 0) * 1.1)
    v = v + n * (fold * .42 * np.clip((r - 1) / 5, 0, 1) * np.clip(1 - np.maximum(q[:, 1], 0) / 9, .3, 1))[:, None]
    s = [(v - a0) @ d for a0, d in zip(hips, D)]
    near = np.where(np.linalg.norm(v - hips[0] - s[0][:, None] * D[0], axis=1) < np.linalg.norm(v - hips[1] - s[1][:, None] * D[1], axis=1), s[0], s[1])
    c = mix(paint(v, REDD), RED, .55 + fold * .5)
    hem = (near > ln - 1.7) & (near < ln - .45)
    zig = .8 + .2 * np.sign(np.sin((q[:, 0] + q[:, 1]) * 3.4))
    c = np.where(hem[:, None], GOLD * zig[:, None], c).astype(np.float32)
    P = [(v, f, c, "cloth")]
    w = curve([T(0, -9.6, 38), T(5, -8.9, 36.6), T(9.4, -5.4, 35.6), T(11.4, 0, 35.6)], 24)  # gold edge of the wrap
    w = np.array([v[np.argmax(v @ o - 30 * np.hypot(*((v - q) @ np.stack([np.cross(o, V(0, 0, 1)), V(0, 0, 1)], 1)).T))] + o * .15 for q in w for o in [unit((q - hip) * V(1, 1, 0))]])
    P.append(part(tube(curve(w[::3], 40), unit(w[12] - hip), .4, .4, 10), GOLD, "gold"))
    # knot and the fall of cloth in front
    P.append(part(solid([(ball(T(0, -10, 38), (2.7, 1.9, 2.5), R), 1), (ball(T(1.4, -10.4, 36.8), (1.7, 1.4, 1.8), R), .5)], .3), RED * .8, "cloth"))
    fr = max(0., float(max(-D[0][1], -D[1][1])))  # follows the leading knee
    K = V(0, -fr * 7 + wind * 1.5, 0)
    for x, l, h0, ph in ((-2.1, 16, 2.7, .4), (2.4, 15.4, 2.8, 2.), (.3, 18, 2.6, 1.2)):
        d = -.35 if x == .3 else 0
        p = curve([T(0, -10.3 + d, 37), T(x * .5, -11 + d, 33.2) + K * .4, T(x, -11 + d, 29) + K * .8, T(x * 1.5, -10.6 + d, 37 - l) + K], 70)
        P.append(ribbon(p, V(0, -1, 0), np.interp(np.linspace(0, 1, 70), [0, .3, 1], [1.1, 1.7, h0]), 1.5, ph, 1, .8))
    if sash:  # the long end that flies out
        b = V(-1, 0, 0) if side else V(-.35, 1, 0)
        o = T(-8.8, -6.4, 35) if side else T(-6, 7, 36.5)
        L = 21 + wind * 5
        z = lambda k: np.sin(phase + k * 4.2) * (.6 + k * 1.6)
        p = curve([T(-1, -10, 38)] * (side > 0) + [o] + [o + b * L * k + V(0, 0, 2.2 * np.sin(k * 5.5 - .6) + z(k) - 1.5 * k + wind * 2 * k) for k in (.3, .62, 1)], 90)
        up = V(0, -.75, .66) if side else V(.8, .2, .6)
        P.append(ribbon(p, up, np.interp(np.linspace(0, 1, 90), [0, .4, 1], [1.3, 2.4, 4.2]), 2.4, phase * .5, 1, .8))
    return P


def tail(T, p):
    pts = p.get("tail") or [(0, 8, 35), (2, 13, 34), (1, 19, 38), (0, 21, 47), (0, 19, 55), (0, 22, 61), (0, 27, 61), (0, 30, 57)]
    sw = np.sin(p.get("phase", 0) + np.arange(len(pts)) * .8) * np.linspace(0, 1.3, len(pts))
    c = curve([T(x + s * .4, y + s * .6, z + s * .4) for (x, y, z), s in zip(pts, sw)], 70)
    r = np.interp(np.linspace(0, 1, 70), [0, .3, 1], [2.3, 1.95, 1.7])
    up = V(1, .3, .2)
    P = [part(tube(c, up, r, r, 20), SKIN, "skin")]
    e, d = c[-1], unit(c[-1] - c[-4])
    b = unit(d + V(*p.get("brush", (0, .1, -.9))))
    s = unit(np.cross(b, V(0, 1, .1)))
    for i in range(9):
        a = i / 8 * 2 * np.pi
        o = s * np.cos(a) + np.cross(b, s) * np.sin(a)
        k = 0 if i == 8 else 1
        q = curve([e - d * 1.2 + o * .5 * k, e + b * 2 + o * 1.7 * k, e + b * 5.6 + o * 1.7 * k, e + b * (9.5 + i % 3) + o * .2 * k + s * .6], 16)
        w = np.interp(np.linspace(0, 1, 16), [0, .35, 1], [1.1, 1.5, .1])
        P.append(part(tube(q, o if k else V(1, 0, 0), w, w * .7, 20, .1, 7), HAIR * (.8 + .1 * (i % 4)), "hair"))
    return P
