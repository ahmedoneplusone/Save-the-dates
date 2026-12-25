# The body without the arm that rests on his hip (his right arm, the viewer's left), for aiming the نبّاطة or a bow: both
# arms are then two-bone pieces (the eating close-up's sleeves and hands, made smaller) that reach for the weapon. The
# sleeve and elbow are cut away along a new edge for the torso, the hand's place on the thobe is filled with its cloth and
# where it lay over the شماغ tied at his waist, the شماغ's checks are carried on from further along.
import os, sys
import numpy as np
from PIL import Image, ImageDraw
SS = 4
EDGE = [(300, 650), (291, 664), (276, 690), (264, 740), (254, 800), (245, 860), (238, 915), (236, 936)]
SASH_TOP, SASH_BOTTOM = 936, 1004

def edge_x(y):
    for (x0, y0), (x1, y1) in zip(EDGE, EDGE[1:]):
        if y0 <= y <= y1: return x0 + (x1 - x0) * (y - y0) / (y1 - y0)
    return None

def armless(path_in, path_out):
    a = np.array(Image.open(path_in).convert('RGBA')).astype(np.int32); H, W = a.shape[:2]
    base = a[860, 330].copy()
    out = a.copy()
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    skin = (abs(r - 233) < 12) & (abs(g - 172) < 14) & (abs(b - 130) < 16) & (a[..., 3] > 200)   # his skin, not the شماغ's pinks
    # the hand on his hip, as a disc grown by a few pixels (its soft rim too): over the thobe it becomes cloth; over the
    # شماغ the checks carry on from whole columns a few checks along (so any seam is a straight up-and-down line)
    ys, xs = np.nonzero(skin[840:980, 180:310]); ys = ys + 840; xs = xs + 180
    cx, cy = xs.mean(), ys.mean(); rad = max(np.hypot(xs - cx, ys - cy).max(), 1) + 4
    row = a[(SASH_TOP + SASH_BOTTOM) // 2, 300:470, :3].astype(float)
    best, period = 1e18, 35
    for P in range(20, 60):
        d = ((row[P:] - row[:-P]) ** 2).mean()
        if d < best: best, period = d, P
    k = int(np.ceil((300 - (cx - rad)) / period))            # the copy comes from the plain checks (x 300 on), not the knot
    print(os.path.basename(path_in), 'hand at', int(cx), int(cy), 'r', int(rad), 'period', period, 'shift', k * period)
    yy, xx = np.mgrid[0:H, 0:W]
    disc = (xx - cx) ** 2 + (yy - cy) ** 2 <= rad ** 2
    for x in range(int(cx - rad) - 1, int(cx + rad) + 2):
        col = disc[:, x]
        if not col.any(): continue
        for y in np.nonzero(col)[0]:
            if SASH_TOP <= y < SASH_BOTTOM + 6: out[y, x] = a[y, x + k * period]
            elif a[y, x, 3] > 0: out[y, x] = base
    # in the شماغ rows, carry whole columns under the disc's span so the checks line up top to bottom
    x0, x1 = int(cx - rad) - 1, int(cx + rad) + 2
    for x in range(x0, x1):
        if disc[SASH_TOP:SASH_BOTTOM, x].any(): out[SASH_TOP:SASH_BOTTOM + 6, x] = a[SASH_TOP:SASH_BOTTOM + 6, x + k * period]
    # everything left of the torso's new edge, above the شماغ, goes (anti-aliased edge)
    keep = Image.new('L', (W * SS, H * SS), 0); d = ImageDraw.Draw(keep)
    poly = [(0, 0), (W, 0), (W, H), (0, H), (0, SASH_TOP - 2)] + [(x, y) for x, y in reversed(EDGE)] + [(EDGE[0][0], 0)]
    d.polygon([(x * SS, y * SS) for x, y in [(EDGE[0][0], 0), (W, 0), (W, H), (0, H), (0, SASH_TOP)] + [(x, y) for x, y in reversed(EDGE)]], fill=255)
    keep = np.array(keep.resize((W, H), Image.LANCZOS)).astype(np.int32)
    zone = np.zeros((H, W), bool); zone[600:SASH_TOP, :330] = True
    alpha = out[..., 3]
    alpha = np.where(zone, alpha * keep // 255, alpha)
    out[..., 3] = alpha
    # the new edge gets the same soft cloth fill as the torso (the cut may run through the sleeve's shading)
    for y in range(650, SASH_TOP):
        ex = edge_x(y)
        if ex is None: continue
        x0 = int(ex) - 1
        for x in range(x0, min(x0 + 26, W)):
            if out[y, x, 3] > 0 and not (out[y, x, 2] > out[y, x, 0] + 25 and y < 700): out[y, x, :3] = base[:3]
    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), 'RGBA').save(path_out)

if __name__ == '__main__':
    src, dst = sys.argv[1], sys.argv[2]
    for c in ('white', 'sugar', 'grey', 'navy', 'brown', 'green'):
        armless(os.path.join(src, 'body_%s.png' % c), os.path.join(dst, 'body_%s_armless.png' % c))
