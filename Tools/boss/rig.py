"""Preview of the harvest-day climber rig: the same pose maths the game uses (Climber.cs), drawn with the parts from
climbers.py over the real trunk art, to tune the كَرّ climb and the net throw before Unity. Board units, y down;
the left farmer faces left (his palm); the right one is the same rig mirrored."""
import math, os, sys
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
PARTS = os.path.join(HERE, 'out', 'boss')
PPU = 6

# ---- the rig's measurements (parts' pivots are their joints; limbs hang straight down from them)
TORSO_PIVOT = (13.0, 36.0)                      # in the torso canvas
NECK = (12.0 - 13.0, 7.0 - 36.0)                # torso-local points (x right, y down, upright torso)
SHOULDER = (13.8 - 13.0, 9.8 - 36.0)
PAD = (18.4 - 13.0, 28.8 - 36.0)
HIPJ = (12.6 - 13.0, 34.0 - 36.0)
UPPER, FORE = 15.0, 16.6                        # shoulder to elbow, elbow to the grip in the fist
THIGH, SHIN = 19.2, 18.4                        # hip to knee, knee to ankle
SOLE = 4.6                                      # ankle to sole, with the foot flat on the trunk
REACH = 29.0                                    # hips from the trunk
ROPE_UP = 10.0                                  # the rope meets the trunk this far above his hips
LEAN = 26.0                                     # degrees back from upright, sitting in the rope

# the trunk's inner edge, measured from bg_palms_left_trunk (every 40 units from y 100)
EDGE_Y = [100, 140, 180, 220, 260, 300, 340, 380, 420, 460, 500, 540, 580, 620, 660, 700]
EDGE_X = [33.3, 30.0, 27.0, 24.0, 21.3, 19.0, 16.7, 15.0, 13.3, 12.0, 11.0, 10.3, 10.0, 10.0, 10.0, 10.0]


def edge(y):
    if y <= EDGE_Y[0]: return EDGE_X[0]
    if y >= EDGE_Y[-1]: return EDGE_X[-1]
    for i in range(len(EDGE_Y) - 1):
        if EDGE_Y[i] <= y <= EDGE_Y[i + 1]:
            k = (y - EDGE_Y[i]) / (EDGE_Y[i + 1] - EDGE_Y[i])
            return EDGE_X[i] + k * (EDGE_X[i + 1] - EDGE_X[i])


def rot(v, deg):
    """Turn a y-down vector clockwise (as seen) by deg."""
    a = math.radians(deg)
    return (v[0] * math.cos(a) - v[1] * math.sin(a), v[0] * math.sin(a) + v[1] * math.cos(a))


def add(a, b, k=1.0):
    return (a[0] + b[0] * k, a[1] + b[1] * k)


def bone_angle(a, b):
    """Clockwise angle that turns a part hanging straight down from a to point at b."""
    return math.degrees(math.atan2(-(b[0] - a[0]), b[1] - a[1]))


def ik(root, target, l1, l2, bend):
    """Two bones from root to target; bend +1 puts the middle joint below the line (elbows), -1 above (knees)."""
    dx, dy = target[0] - root[0], target[1] - root[1]
    d = max(abs(l1 - l2) + 0.01, min(l1 + l2 - 0.01, math.hypot(dx, dy)))
    a = math.acos(max(-1, min(1, (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d))))
    phi = math.atan2(dy, dx)
    c1 = (root[0] + l1 * math.cos(phi + a), root[1] + l1 * math.sin(phi + a))
    c2 = (root[0] + l1 * math.cos(phi - a), root[1] + l1 * math.sin(phi - a))
    mid = c1 if (c1[1] > c2[1]) == (bend > 0) else c2
    end = (root[0] + dx / math.hypot(dx, dy) * d, root[1] + dy / math.hypot(dx, dy) * d) if math.hypot(dx, dy) > 0 else target
    return mid, end


def ease(k):
    k = max(0.0, min(1.0, k))
    return k * k * (3 - 2 * k)


class Pose:
    def __init__(self, hip_y):
        self.hip_y = hip_y
        self.hip_in = 0.0          # pulled in towards the trunk
        self.lean = LEAN
        self.rope_y = hip_y - ROPE_UP
        self.feet = [hip_y + 15.0, hip_y + 19.0]
        self.lift = [0.0, 0.0]
        self.turn = 1.0            # upper body: 1 faces the palm, -1 faces the board
        self.throw_hand = None     # board point for the near hand while throwing (None: on the rope)
        self.ball = False
        self.head_tilt = 0.0


def solve(p):
    """Every part's pivot, angle and horizontal scale for a pose (the left farmer)."""
    H = (edge(p.hip_y) + REACH - p.hip_in, p.hip_y)
    out = {}
    s = p.turn
    lean = -p.lean * 0.4 + (p.lean + p.lean * 0.4) * (s + 1) / 2     # facing the board he sits up, leaning back towards the palm

    def T(v):  # torso-local to board, with the upper body's turn (a horizontal squash about the hips)
        r = rot((v[0] * s, v[1]), lean * (1 if s >= 0 else 1))
        return add(H, r)

    tor_ang = lean
    out['torso'] = (H, tor_ang, s)
    neck = T(NECK)
    out['head'] = (neck, tor_ang * 0.45 + p.head_tilt, s)
    sh = T(SHOULDER)
    pad = add(H, rot(PAD, p.lean))                 # the strap stays at his lower back
    R = (edge(p.rope_y), p.rope_y)
    # the rope: near strand in front, far strand a little higher (the loop seen from the side)
    out['rope_far'] = (add(pad, (0, -1.4)), add(R, (0.4, -1.6)))
    out['rope_near'] = (pad, R)
    out['rope_wrap'] = (R, (R[0] - 14, R[1] - 2.0))
    out['pad'] = (add(pad, rot((1.6, 0), p.lean)), p.lean + 90, 1)    # edge-on, round his lower back
    # hands on the rope, between his back and the trunk
    grip_n = add(pad, (R[0] - pad[0], R[1] - pad[1]), 0.56)
    grip_f = add(add(pad, (R[0] - pad[0], R[1] - pad[1]), 0.64), (0, -1.4))
    hn = p.throw_hand if p.throw_hand is not None else grip_n
    for tag, tgt, bend in (('n', hn, 1), ('f', grip_f if p.turn > 0 else add(sh, (8 * s, 10)), 1)):
        el, hand = ik(sh, tgt, UPPER, FORE, bend)
        out['arm_' + tag] = (sh, bone_angle(sh, el), s)
        out['fore_' + tag] = (el, bone_angle(el, hand), s)
        out['hand_' + tag] = hand
    # legs: hips to feet flat on the trunk
    hj = add(H, rot(HIPJ, p.lean))
    for i, tag in enumerate(('n', 'f')):
        fy = p.feet[i]
        ankle = (edge(fy) + SOLE + p.lift[i] * 4.5, fy)
        knee, ankle = ik(hj, ankle, THIGH, SHIN, -1)
        out['thigh_' + tag] = (hj, bone_angle(hj, knee), 1)
        out['shin_' + tag] = (knee, bone_angle(knee, ankle), 1)
        out['foot_' + tag] = (ankle, 90 - p.lift[i] * 25, 1)
    out['H'] = H
    out['R'] = R
    return out


# ---------------------------------------------------------------------------------------------------- drawing
_cache = {}


def part(name):
    if name not in _cache:
        _cache[name] = Image.open(os.path.join(PARTS, name + '.png')).convert('RGBA')
    return _cache[name]


PIVOTS = {}


def load_pivots():
    import json
    for e in json.load(open(os.path.join(HERE, 'out', 'entries.json'))):
        n = e['file'][5:-4]
        PIVOTS[n] = (e['pivot']['x'], e['height'] - e['pivot']['y'])


def blit(canvas, name, at, ang, sx, origin, scale, tint=None):
    im = part(name)
    if tint is not None:
        r, g, b, a = im.split()
        from PIL import ImageEnhance
        im = Image.merge('RGBA', (r.point(lambda v: int(v * tint)), g.point(lambda v: int(v * tint)), b.point(lambda v: int(v * tint)), a))
    px, py = PIVOTS[name]
    k = scale / PPU
    w, h = max(1, int(round(im.width * k * abs(sx)))), max(1, int(round(im.height * k)))
    if abs(sx) < 0.02:
        return
    im = im.resize((w, h), Image.LANCZOS)
    if sx < 0:
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
        px = (im.width / (k * abs(sx)) - px)
    px *= k * abs(sx); py *= k
    # put the pivot at the centre of a padded square, then turn
    R = int(math.hypot(max(px, w - px), max(py, h - py))) + 2
    pad = Image.new('RGBA', (2 * R, 2 * R), (0, 0, 0, 0))
    pad.alpha_composite(im, (int(round(R - px)), int(round(R - py))))
    pad = pad.rotate(-ang, resample=Image.BICUBIC)
    x = (at[0] - origin[0]) * scale - R
    y = (at[1] - origin[1]) * scale - R
    canvas.alpha_composite(pad, (int(round(x)), int(round(y))))


def rope(canvas, a, b, origin, scale, name='rope'):
    tile = part(name)
    L = math.hypot(b[0] - a[0], b[1] - a[1]) * scale
    if L < 1: return
    th = tile.height * scale / PPU
    tw = tile.width * scale / PPU
    t = tile.resize((max(1, int(round(tw))), max(1, int(round(th)))), Image.LANCZOS)
    strip = Image.new('RGBA', (int(L) + 1, t.height), (0, 0, 0, 0))
    x = 0
    while x < L:
        strip.alpha_composite(t, (int(x), 0)); x += t.width
    ang = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
    R = int(math.hypot(strip.width, strip.height)) + 2
    pad = Image.new('RGBA', (2 * R, 2 * R), (0, 0, 0, 0))
    pad.alpha_composite(strip, (R, R - strip.height // 2))
    pad = pad.rotate(-ang, resample=Image.BICUBIC)
    canvas.alpha_composite(pad, (int(round((a[0] - origin[0]) * scale - R)), int(round((a[1] - origin[1]) * scale - R))))


def render(pose, tag, canvas, origin, scale, trunk=None, net_at=None, cord_to=None, mirror=False):
    o = solve(pose)
    dark = 0.8
    order = [('arm_f', 'arm', dark), ('fore_f', 'forearm', dark), ('thigh_f', 'thigh', dark), ('shin_f', 'shin', dark), ('foot_f', 'foot', dark)]
    for key, nm, t in order:
        at, ang, sx = o[key]
        blit(canvas, 'climber_%s_%s' % (tag, nm), at, ang, sx, origin, scale, t)
    rope(canvas, *o['rope_far'], origin, scale)
    at, ang, sx = o['pad']; blit(canvas, 'climb_pad', at, ang, sx, origin, scale)
    at, ang, sx = o['thigh_n']; blit(canvas, 'climber_%s_thigh' % tag, at, ang, sx, origin, scale)
    at, ang, sx = o['torso']; blit(canvas, 'climber_%s_torso' % tag, at, ang, sx, origin, scale)
    for key, nm in (('shin_n', 'shin'), ('foot_n', 'foot')):
        at, ang, sx = o[key]; blit(canvas, 'climber_%s_%s' % (tag, nm), at, ang, sx, origin, scale)
    rope(canvas, *o['rope_near'], origin, scale)
    rope(canvas, *o['rope_wrap'], origin, scale)
    at, ang, sx = o['head']; blit(canvas, 'climber_%s_head' % tag, at, ang, sx, origin, scale)
    for key, nm in (('arm_n', 'arm'), ('fore_n', 'forearm')):
        at, ang, sx = o[key]; blit(canvas, 'climber_%s_%s' % (tag, nm), at, ang, sx, origin, scale)
    if pose.ball:
        blit(canvas, 'net_ball', o['hand_n'], 0, 1, origin, scale)
    if cord_to is not None:
        rope(canvas, o['hand_n'], cord_to, origin, scale, 'cord')
    return o


load_pivots()
