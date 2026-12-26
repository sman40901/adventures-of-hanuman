"""Every pose of the child in the game. Angles are in radians from hanging straight down; positive swings forward.

leg_l and leg_r are (thigh, shin). An arm has up and fore (upper arm and forearm), or hand (a point to reach).
yaw turns him to the right of the screen: 0 looks at us, 1.57 is a side view, 3.14 shows his back. roll tips him clockwise.
His right hand is the one nearest to us when he faces right.
"""
from math import cos, pi, sin

TAU = 2 * pi
TAIL_UP = [(0, 8, 35), (2, 14, 34), (2, 21, 36), (1, 25, 43), (0, 25, 51), (0, 28, 58), (0, 33, 59), (0, 37, 56)]
TAIL_FLY = [(0, 8, 35), (0, 14, 34), (2, 20, 31), (0, 25, 24), (-2, 27, 16), (0, 30, 9), (2, 34, 4), (0, 38, 2)]
MACE = dict(holds="mace", curl=1.3)


def idle(i):
    s = sin(i / 4 * TAU)
    return dict(yaw=.3, phase=i / 4 * TAU, bob=s * .5, sash_side=1, wind=.3, nod=s * .02, look=-.12,
                tail=[(6, 6, 36), (13, 6, 36), (16.5, 5, 42), (17, 5, 50), (18, 5, 56), (22, 5, 59), (26, 5, 57)], brush=(.25, 0, -1.2),
                left=dict(hand=(5.2, -10.6, 48.3), pole=(1, .5, -.7), palm=(0, 1, 0), curl=.35), right=dict(hand=(-6, -10.8, 46.8), pole=(-1, .5, -.7), palm=(0, 1, 0), curl=.35),
                leg_l=(.02, -.04), leg_r=(.02, -.04), mace=((0, -10.2, 47), (.62, 0, .8)))


def run(i):
    p = i / 10 * TAU
    w, c = sin(p), cos(p)
    return dict(yaw=1.0, look=-.5, lean=.22, nod=-.12, bob=-abs(c) * 2.6 + 1.6, twist=w * .22, phase=p, wind=1, blow=.7, tail=TAIL_UP,
                leg_r=(w * .95 + .15, w * .95 - max(0, c) * 1.35 - .1), leg_l=(-w * .95 + .15, -w * .95 - max(0, -c) * 1.35 - .1),
                right=dict(up=-w * .95, fore=-w * .8 + 1.35, curl=1.2), left=dict(up=w * .7 + .2, fore=w * .5 + 1.5, axis=(.15, -.55, .85), **MACE))


def throw(i):
    q = [dict(right=dict(up=-2.3, fore=-3.0, curl=.7, holds="stone"), lean=-.12, twist=-.45), dict(right=dict(up=3.3, fore=3.15, out=.4, reach=1.4, curl=.7, holds="stone"), lean=.06, twist=0),
         dict(right=dict(up=1.6, fore=1.45, curl=.2), lean=.26, twist=.4), dict(right=dict(up=1., fore=1.1, curl=.4), lean=.18, twist=.25)][i]
    return dict(yaw=.95, look=-.4, nod=-.05, phase=float(i), wind=.6, blow=.3, mouth=.4, tail=TAIL_UP, leg_r=(-.5, -.7), leg_l=(.6, .05), left=dict(up=.3, fore=1.5, axis=(.15, -.5, .85), **MACE), **q)


def climb(i):
    s = sin(i / 4 * TAU + .6)
    return dict(yaw=2.9, phase=i / 4 * TAU, wind=.1, nod=-.25, tail=[(0, 8, 35), (2, 12, 32), (5, 15, 28), (8, 16, 33), (9, 16, 40), (12, 16, 45), (16, 16, 44)], brush=(.4, 0, -1), sash=0,
                right=dict(hand=(-8, -9, 66 + s * 6), pole=(-1, .6, -.5), curl=1.2, palm=(0, -1, 0), reach=1.12), left=dict(hand=(8, -9, 66 - s * 6), pole=(1, .6, -.5), curl=1.2, palm=(0, -1, 0), reach=1.12),
                leg_r=(.85 - s * .45, -.45 + s * .3, .12), leg_l=(.85 + s * .45, -.45 - s * .3, .12), mace=((2, 9.5, 46), (-.55, .05, .8)))


def fly(i):
    s = sin(i / 4 * TAU)
    return dict(yaw=1.05, look=-.55, roll=1.25, nod=-1.15, phase=i / 4 * TAU, wind=1, blow=1, mouth=.25, tail=TAIL_FLY, brush=(0, .1, -.4), foot=-.9,
                leg_r=(-.12 + s * .12, -.4 + s * .1), leg_l=(.14 - s * .12, -.25 - s * .1), right=dict(up=1.95, fore=2.25, out=.3, curl=.2, reach=1.05), left=dict(up=2.3, fore=2.6, out=.35, axis=(.2, -.8, .5), **MACE))


def spin(i):
    return dict(yaw=1.2, look=-.3, roll=i / 8 * TAU, lean=.75, nod=.25, phase=0., wind=.3, blow=.3, mouth=.4, pivot=42, tail=[(0, 8, 35), (1, 13, 34), (2, 19, 37), (1, 21, 44), (0, 18, 51), (0, 15, 55)],
                leg_r=(2.1, -.5), leg_l=(1.9, -.7), right=dict(up=1.1, fore=1.3, curl=.9), left=dict(up=1.1, fore=1.3, axis=(.3, .2, .9), **MACE))


JUMP = dict(yaw=1., look=-.5, lean=.14, nod=-.2, phase=1., wind=.8, blow=.3, mouth=.3, tail=TAIL_UP, foot=-.4, leg_r=(1.25, -.35), leg_l=(-.15, -1.1),
            right=dict(up=-1.1, fore=-.1, out=.5, curl=1.), left=dict(up=2.2, fore=2.7, axis=(.1, -.6, .8), **MACE))
FALL = dict(yaw=1., look=-.5, nod=.08, phase=3., wind=.6, blow=1., mouth=.35, tail=TAIL_UP, foot=-.3, leg_r=(.75, 0.), leg_l=(-.3, -.95),
            right=dict(up=1.7, fore=2.3, out=.6, curl=.2), left=dict(up=1.6, fore=2.4, out=.7, axis=(.2, -.5, .8), **MACE))
HURT = dict(yaw=.8, look=-.4, lean=-.35, nod=-.2, phase=2., wind=.9, blow=.5, mouth=.7, tail=TAIL_UP, leg_r=(.85, .15), leg_l=(.2, -.3),
            right=dict(up=1.5, fore=2., out=.6, curl=.2), left=dict(up=-1., fore=-.4, out=.7, axis=(.2, .5, .8), **MACE))

# clip: frames per second, loops, poses
CLIPS = {"idle": (4, True, [idle(i) for i in range(4)]), "run": (14, True, [run(i) for i in range(10)]), "jump": (1, True, [JUMP]), "fall": (1, True, [FALL]),
         "throw": (12, False, [throw(i) for i in range(4)]), "climb": (7, True, [climb(i) for i in range(4)]), "hurt": (1, True, [HURT]), "fly": (9, True, [fly(i) for i in range(4)]), "spin": (19, True, [spin(i) for i in range(8)])}


def close_up(m):
    """Reaching for the sun, mouth opening from 0 to 1."""
    return dict(yaw=.85, look=-.3 + m * .1, nod=-.12 - m * .12, lean=.12, phase=1. + m, wind=.8, blow=.45, mouth=m, tail=TAIL_UP, leg_l=(0, 0), leg_r=(0, 0),
                left=dict(up=1.95, fore=2.0, out=.12, curl=.12, reach=1.55, palm=(0, 0, -1)), right=dict(up=1.15 + m * .1, fore=1.3 + m * .1, out=.2, curl=.12, reach=1.5, palm=(0, 0, -1)))


# ---------- the comic style: a bigger head, bolder moves and empty hands ----------
def free(p, **k):
    """A pose without the mace, its limbs changed by k."""
    p = {**p, **k}
    p.pop("mace", None)
    p["left"] = {a: b for a, b in p["left"].items() if a not in ("holds", "axis")}
    return p


def comic_idle(i):
    s = sin(i / 4 * TAU)
    return free(idle(i), yaw=.45, look=-.2, lean=.06 + s * .01, bob=-.8 + s * .4, leg_l=(.3, -.25, .2), leg_r=(-.05, -.35, .2), wind=.4,
                left=dict(up=.1, fore=.7 + s * .05, out=.75, curl=.6), right=dict(hand=(-10.5, -5, 37), pole=(-1, .1, .1), curl=1.4, palm=(.3, .9, 0)))


def comic_run(i):
    w, c = sin(i / 10 * TAU), cos(i / 10 * TAU)
    return free(run(i), lean=.34, nod=-.2, leg_r=(w * 1.1 + .25, w * 1.1 - max(0, c) * 1.5 - .1), leg_l=(-w * 1.1 + .25, -w * 1.1 - max(0, -c) * 1.5 - .1),
                right=dict(up=-w * 1.15, fore=-w * .9 + 1.35, out=.4, curl=1.4), left=dict(up=w * 1.15, fore=w * .9 + 1.35, out=.4, curl=1.4))


def comic_throw(i):
    return free(throw(i), left=dict(up=[1.3, 1., -.5, -.4][i], fore=[1.5, 1.4, .3, .4][i], out=.6, curl=.2), right=[dict(up=-2., fore=-2.7, out=.4, reach=1.35, curl=.7, holds="stone"), dict(up=2., fore=2.35, out=.1, reach=1.5, curl=.7, holds="stone"), dict(up=1.5, fore=1.4, out=.1, reach=1.4, curl=.2), dict(up=1., fore=1.1, out=.3, reach=1.1, curl=.5)][i])


def comic_fly(i):
    s = sin(i / 4 * TAU)
    return free(fly(i), nod=-1.05, left=dict(up=2.5, fore=2.75, out=.4, curl=1.4, reach=1.2), right=dict(up=-.35 + s * .08, fore=.15, out=.5, curl=1.4))


COMIC = {"idle": (4, True, [comic_idle(i) for i in range(4)]), "run": (14, True, [comic_run(i) for i in range(10)]),
         "jump": (1, True, [free(JUMP, left=dict(up=2.3, fore=2.9, out=.5, curl=1.4, reach=1.2), right=dict(up=-1.1, fore=-.1, out=.6, curl=1.4))]),
         "fall": (1, True, [free(FALL, left=dict(up=1.7, fore=2.4, out=.9, curl=.15), right=dict(up=.9, fore=1.3, out=.9, curl=.15))]),
         "throw": (12, False, [comic_throw(i) for i in range(4)]), "climb": (7, True, [free(climb(i), right=dict(climb(i)["right"], reach=1.3), left=dict(climb(i)["left"], reach=1.3)) for i in range(4)]),
         "hurt": (1, True, [free(HURT, left=dict(up=-1., fore=-.4, out=.8, curl=.2), right=dict(up=.8, fore=1.1, out=.9, curl=.2))]),
         "fly": (9, True, [comic_fly(i) for i in range(4)]), "spin": (19, True, [free(spin(i), left=dict(up=1.1, fore=1.3, curl=1.2)) for i in range(8)])}
