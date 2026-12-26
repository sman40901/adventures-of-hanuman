"""Building blocks: solid shapes blended together, tubes, ribbons and strings of beads.

Units: the child stands about 93 units tall. x is his left, z is up and he looks towards -y.
A part is (vertices, faces, colours, material).
"""
import numpy as np
from skimage.measure import marching_cubes

V = lambda *a: np.array(a, np.float32)


def unit(a):
    a = np.asarray(a, np.float32)
    return a / (np.linalg.norm(a, axis=-1, keepdims=True) + 1e-9)


def rot(axis, angle):
    c, s = np.cos(angle), np.sin(angle)
    return np.array({"x": [[1, 0, 0], [0, c, -s], [0, s, c]], "y": [[c, 0, s], [0, 1, 0], [-s, 0, c]], "z": [[c, -s, 0], [s, c, 0], [0, 0, 1]]}[axis], np.float32)


# ---- solids: each gives a distance and the box it lives in ----
def ball(c, r, m=None):
    """Ellipsoid with centre c and radii r, turned by the matrix m."""
    c, r = V(*c), V(*r)

    def f(p):
        q = p - c
        if m is not None:
            q = q @ m
        k0, k1 = np.linalg.norm(q / r, axis=-1), np.linalg.norm(q / (r * r), axis=-1)
        return k0 * (k0 - 1) / (k1 + 1e-6)
    return f, c - r.max(), c + r.max()


def limb(a, b, ra, rb):
    """Round-ended cone from a to b."""
    a, b = V(*a), V(*b)
    d, r = b - a, max(ra, rb)

    def f(p):
        q = p - a
        h = np.clip(q @ d / (d @ d + 1e-9), 0, 1)
        return np.linalg.norm(q - h[..., None] * d, axis=-1) - (ra + (rb - ra) * h)
    return f, np.minimum(a, b) - r, np.maximum(a, b) + r


def drum(a, b, ra, rb):
    """Cone from a to b with flat ends."""
    a, b = V(*a), V(*b)
    d = b - a
    n = np.linalg.norm(d)
    d, r = d / n, max(ra, rb)

    def f(p):
        q = p - a
        h = q @ d
        s = np.linalg.norm(q - h[..., None] * d, axis=-1) - (ra + (rb - ra) * np.clip(h / n, 0, 1))
        e = np.abs(h - n / 2) - n / 2
        return np.minimum(np.maximum(s, e), 0) + np.hypot(np.maximum(s, 0), np.maximum(e, 0))
    return f, np.minimum(a, b) - r, np.maximum(a, b) + r


def solid(steps, h=.4, pad=1.5):
    """Blend solids in order. A step is (solid, softness) to add or (solid, softness, 'cut') to carve away."""
    add = [s for s in steps if len(s) == 2]
    lo, hi = np.min([s[0][1] for s in add], 0) - pad, np.max([s[0][2] for s in add], 0) + pad
    n = np.ceil((hi - lo) / h).astype(int) + 1
    ax = [lo[i] + h * np.arange(n[i], dtype=np.float32) for i in range(3)]
    D = np.full(n, 9., np.float32)
    for s in steps:
        (f, a, b), k = s[0], max(s[1], 1e-3)
        i0, i1 = np.clip(np.floor((a - lo - k - 2) / h).astype(int), 0, n), np.clip(np.ceil((b - lo + k + 2) / h).astype(int), 0, n)
        w = tuple(slice(*q) for q in zip(i0, i1))
        d, D0 = f(np.stack(np.meshgrid(*[ax[i][w[i]] for i in range(3)], indexing="ij"), -1)), D[w]
        if len(s) == 2:
            e = np.maximum(k - np.abs(D0 - d), 0) / k
            D[w] = np.minimum(D0, d) - e * e * k / 4
        else:
            e = np.maximum(k - np.abs(D0 + d), 0) / k
            D[w] = np.maximum(D0, -d) + e * e * k / 4
    D[np.abs(D) < .03 * h] = .03 * h  # keeps the surface off the grid points, where it would break into slivers
    v, t, _, _ = marching_cubes(D, 0)
    return v.astype(np.float32) * h + lo, t[:, ::-1]


# ---- surfaces ----
def curve(pts, n):
    """n points on a smooth curve through pts (rows may carry extra values such as a radius)."""
    p = np.asarray(pts, np.float32)
    p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    t = np.linspace(0, len(p) - 3 - 1e-4, n)
    i, f = t.astype(int), (t % 1)[:, None]
    a, b, c, d = p[i], p[i + 1], p[i + 2], p[i + 3]
    return .5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3)


def grid_faces(n, m, wrap):
    i, j = np.meshgrid(np.arange(n - 1), np.arange(m if wrap else m - 1), indexing="ij")
    a, b = i * m + j, i * m + (j + 1) % m
    q = np.stack([a, b, b + m, a + m], -1).reshape(-1, 4)
    return np.vstack([q[:, [0, 1, 2]], q[:, [0, 2, 3]]])


def tube(path, up, width, thick, sides=16, groove=0, ridges=5, phase=0.):
    """A tapering lock or cord along path. up is the outward direction per point; groove cuts strands into it."""
    path = np.asarray(path, np.float32)
    t = unit(np.gradient(path, axis=0))
    up = np.broadcast_to(np.asarray(up, np.float32), path.shape)
    side = unit(np.cross(t, up))
    nrm = np.cross(side, t)
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    s = 1 + groove * np.cos(a * ridges + phase)
    w, k = np.broadcast_to(width, len(path))[:, None, None], np.broadcast_to(thick, len(path))[:, None, None]
    v = path[:, None] + side[:, None] * (np.cos(a) * s)[None, :, None] * w + nrm[:, None] * (np.sin(a) * s)[None, :, None] * k
    f = grid_faces(len(path), sides, True)
    caps = [[b, b + (i + 1), b + i] if b == 0 else [b, b + i, b + i + 1] for b in (0, (len(path) - 1) * sides) for i in range(1, sides - 1)]
    return v.reshape(-1, 3), np.vstack([f, caps])


_u, _w = np.meshgrid(np.linspace(0, np.pi, 9), np.linspace(0, 2 * np.pi, 12, endpoint=False), indexing="ij")
_ball = np.stack([np.sin(_u) * np.cos(_w), np.sin(_u) * np.sin(_w), np.cos(_u)], -1).reshape(-1, 3).astype(np.float32)
_ballf = grid_faces(9, 12, True)


def beads(pts, r):
    """A small ball on every point."""
    pts = np.asarray(pts, np.float32)
    r = np.broadcast_to(np.asarray(r, np.float32), len(pts))
    return (pts[:, None] + _ball[None] * r[:, None, None]).reshape(-1, 3), np.vstack([_ballf + i * len(_ball) for i in range(len(pts))])


def orb(c, r, n=48, m=None):
    u, w = np.meshgrid(np.linspace(0, np.pi, n), np.linspace(0, 2 * np.pi, 2 * n, endpoint=False), indexing="ij")
    v = np.stack([np.sin(u) * np.cos(w), np.sin(u) * np.sin(w), np.cos(u)], -1).reshape(-1, 3).astype(np.float32) * V(*r)
    return (v if m is None else v @ m.T) + V(*c), grid_faces(n, 2 * n, True)


def ring(c, axis, r, squash=1., n=40, side=(1, 0, 0)):
    """Points on a circle round a limb."""
    axis = unit(axis)
    s = unit(V(*side) - axis * (V(*side) @ axis))
    q = np.cross(axis, s)
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)[:, None]
    return V(*c) + (np.cos(a) * s + np.sin(a) * q * squash) * r


def lathe(profile, m, c, n=40, flute=0, k=8):
    """Turn a profile [(height, radius)] round an axis; flute adds lobes."""
    p = np.asarray(profile, np.float32)
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    r = p[:, 1:2] * (1 + flute * np.abs(np.cos(a * k / 2))[None] * (p[:, 2:3] if p.shape[1] > 2 else 1))
    v = np.stack([r * np.cos(a), r * np.sin(a), np.repeat(p[:, :1], n, 1)], -1).reshape(-1, 3)
    return v @ m.T + V(*c), grid_faces(len(p), n, True)
