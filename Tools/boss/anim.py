"""The climber's moves over time, as the game plays them (Climber.cs mirrors these numbers):
a كَرّ step (lean in and flick the rope up the trunk, then walk the feet up under him) and a net throw (turn to the
dates, wind up, throw, hold the cord while the net flies, tug it shut on the bunch, let go, turn back)."""
import math
import rig
from rig import Pose, ease, LEAN, ROPE_UP

STEP = 13.0           # units climbed per step
STEP_TIME = 0.62      # seconds per step

THROW_TURN = 0.16
THROW_WIND = 0.42
THROW_RELEASE = 0.50
THROW_FLIGHT = 0.45
THROW_LAND = THROW_RELEASE + THROW_FLIGHT   # 0.95
THROW_TUG = 1.20
THROW_LET_GO = 1.32
THROW_END = 1.50


def win(u, a, b):
    return max(0.0, min(1.0, (u - a) / (b - a)))


def bump(u, a, b):
    k = win(u, a, b)
    return math.sin(math.pi * k) if 0 < k < 1 else 0.0


def step_pose(base_hip, u, dy):
    """One step of the climb, u in 0..1, dy = -STEP going up."""
    p = Pose(base_hip)
    p.rope_y = base_hip - ROPE_UP + dy * ease(win(u, 0.0, 0.32))
    p.hip_in = 4.0 * bump(u, 0.0, 0.42)
    p.lean = LEAN - 10.0 * bump(u, 0.0, 0.42)
    p.hip_y = base_hip + dy * ease(win(u, 0.28, 1.0))
    f0, f1 = base_hip + 15.0, base_hip + 19.0
    a = win(u, 0.30, 0.62)
    b = win(u, 0.60, 0.94)
    p.feet = [f0 + dy * ease(a), f1 + dy * ease(b)]
    p.lift = [math.sin(math.pi * a) if 0 < a < 1 else 0.0, math.sin(math.pi * b) if 0 < b < 1 else 0.0]
    p.head_tilt = -5.0 * bump(u, 0.0, 0.42)
    return p


def throw_pose(hip, t, target):
    """The near arm throws at target (a board point); returns the pose and where the net is (None until it flies)."""
    p = Pose(hip)
    if t < THROW_TURN:
        p.turn = 1.0 - 2.0 * ease(t / THROW_TURN)
    elif t < THROW_END - 0.16:
        p.turn = -1.0
    else:
        p.turn = -1.0 + 2.0 * ease((t - (THROW_END - 0.16)) / 0.16)
    o = rig.solve(p)
    # the shoulder, to aim from
    sh = rig.add(o['H'], rig.rot((rig.SHOULDER[0] * p.turn, rig.SHOULDER[1]), o['torso'][1]))
    dx, dy = target[0] - sh[0], target[1] - sh[1]
    L = math.hypot(dx, dy) or 1
    aim = (dx / L, dy / L)
    back = (sh[0] - 7.0, sh[1] - 14.0)             # wound up behind his head
    reach = (sh[0] + aim[0] * 26, sh[1] + aim[1] * 26)
    pull = (sh[0] - 2.0, sh[1] + 12.0)              # tugging the cord in to his side
    rest = None
    if THROW_TURN <= t < THROW_WIND:
        k = ease(win(t, THROW_TURN, THROW_WIND))
        p.throw_hand = back if k >= 1 else lerp(o['hand_n'], back, k)
        p.ball = True
        p.lean = LEAN + 4
    elif THROW_WIND <= t < THROW_RELEASE + 0.04:
        k = ease(win(t, THROW_WIND, THROW_RELEASE))
        p.throw_hand = lerp(back, reach, k)
        p.ball = t < THROW_RELEASE
    elif THROW_RELEASE + 0.04 <= t < THROW_LAND:
        p.throw_hand = reach
    elif THROW_LAND <= t < THROW_TUG:
        k = ease(win(t, THROW_LAND + 0.04, THROW_TUG))
        p.throw_hand = lerp(reach, pull, k)
        p.lean = LEAN + 6 * k
    elif THROW_TUG <= t < THROW_END - 0.16:
        p.throw_hand = pull
    p.head_tilt = -8.0 if THROW_TURN <= t < THROW_END - 0.16 else 0.0
    net = None
    if THROW_RELEASE <= t < THROW_LAND:
        k = (t - THROW_RELEASE) / THROW_FLIGHT
        start = reach
        x = start[0] + (target[0] - start[0]) * k
        y = start[1] + (target[1] - start[1]) * k - math.sin(math.pi * k) * 46.0
        net = (x, y, k)
    return p, net


def lerp(a, b, k):
    return (a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k)
