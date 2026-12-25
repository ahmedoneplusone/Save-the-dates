# حمودي's focused face while he aims: narrowed eyes under furrowed brows, lips pressed with the tip of his tongue
# poking out of the corner; at full stretch he shuts one eye to sight along the shot. Made from his own face picture
# like Tools/kid/faces.py (the nose and blush are kept; the eyes, brows and mouth are redrawn).
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw
SS = 4
EYE = (36, 26, 32, 255); MOUTH = (124, 39, 53, 255); TONGUE = (255, 141, 159, 255); WHITE = (255, 255, 255, 255)
SC = [(101, 158, 58, 72), (285, 153, 58, 71)]
BROWS = [(30, 30, 160, 92), (220, 0, 350, 56)]          # boxes round his brows in the face picture
MOUTHBOX = (130, 250, 270, 329)

def S(*v): return [x * SS for x in v]

def load(path):
    return Image.open(path).convert('RGBA').crop((192, 326, 587, 655))

def clear_eyes(a):
    H, W = a.shape[:2]; yy, xx = np.mgrid[0:H, 0:W]
    for cx, cy, rx, ry in SC:
        m = ((xx - cx) / (rx + 5.0)) ** 2 + ((yy - cy) / (ry + 5.0)) ** 2 <= 1
        r, g = a[..., 0].astype(int), a[..., 1].astype(int)
        blush = (r > 200) & (g < 170) & (g > 100) & (abs(r - g) > 60)
        a[m & ~blush] = 0

def clear_box(a, box, keep_blush=True):
    x0, y0, x1, y1 = box; sub = a[y0:y1, x0:x1]
    if not keep_blush: sub[...] = 0; return
    r, g = sub[..., 0].astype(int), sub[..., 1].astype(int)
    blush = (r > 200) & (g < 170) & (g > 100) & (abs(r - g) > 60)
    sub[~blush] = 0

def eye_layer(W, H, cx, cy, rx, ry, lid_out, lid_in, inner_right, look=(0, -8), shut=False):
    """One eye on its own layer: the white and pupil, cut off above a slanted lid, with the lid's dark edge."""
    L = Image.new('RGBA', (W * SS, H * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(L)
    if shut:
        # sighting along the shot: the eye squeezed shut, a curve with a crease above it at the outer corner
        d.arc(S(cx - rx * 0.95, cy - ry * 0.55, cx + rx * 0.95, cy + ry * 0.75), 15, 165, fill=EYE, width=13 * SS)
        ox = cx - rx * 0.9 if inner_right else cx + rx * 0.9
        sgn = -1 if inner_right else 1
        d.line(S(ox, cy + 4, ox + sgn * 22, cy - 10), fill=EYE, width=8 * SS)
        d.line(S(ox, cy + 12, ox + sgn * 24, cy + 14), fill=EYE, width=7 * SS)
        return L.resize((W, H), Image.LANCZOS)
    d.ellipse(S(cx - rx, cy - ry, cx + rx, cy + ry), fill=WHITE)
    px, py = cx + 8 + look[0], cy + 10 + look[1]
    d.ellipse(S(px - 35, py - 42, px + 35, py + 42), fill=EYE)
    d.ellipse(S(px - 27, py - 30, px - 3, py - 6), fill=WHITE)
    d.ellipse(S(px + 9, py + 12, px + 21, py + 24), fill=(225, 220, 222, 255))
    # the lid: everything above the line from the outer corner (higher) to the inner corner (lower) is cut away
    xo, xi = (cx - rx - 8, cx + rx + 8) if inner_right else (cx + rx + 8, cx - rx - 8)
    yo, yi = cy - ry * lid_out, cy - ry * lid_in
    m = Image.new('L', (W * SS, H * SS), 255); md = ImageDraw.Draw(m)
    md.polygon(S(xo, yo, xi, yi, xi, cy - ry - 30, xo, cy - ry - 30), fill=0)
    a = np.array(L); a[..., 3] = np.minimum(a[..., 3], np.array(m)); L = Image.fromarray(a, 'RGBA'); d = ImageDraw.Draw(L)
    # the lid's edge, following the cut across the eye
    t0, t1 = 0.06, 0.94
    d.line(S(xo + (xi - xo) * t0, yo + (yi - yo) * t0, xo + (xi - xo) * t1, yo + (yi - yo) * t1), fill=EYE, width=11 * SS)
    return L.resize((W, H), Image.LANCZOS)

def make(path_default, level):
    base = load(path_default); a = np.array(base)
    clear_eyes(a)
    for b in BROWS: clear_box(a, b)
    clear_box(a, MOUTHBOX, keep_blush=False)
    im = Image.fromarray(a, 'RGBA'); W, H = im.size
    # brows drawn down toward the middle
    L = Image.new('RGBA', (W * SS, H * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(L)
    drop = 10 if level == 1 else 16
    d.line(S(44, 52, 142, 66 + drop), fill=EYE, width=16 * SS)
    d.line(S(248, 64 + drop, 340, 46), fill=EYE, width=16 * SS)
    for x, y in ((44, 52), (142, 66 + drop), (248, 64 + drop), (340, 46)):
        d.ellipse(S(x - 8, y - 8, x + 8, y + 8), fill=EYE)
    im.alpha_composite(L.resize((W, H), Image.LANCZOS))
    cl, cr = SC
    if level == 1:
        im.alpha_composite(eye_layer(W, H, *cl, lid_out=0.30, lid_in=0.02, inner_right=True))
        im.alpha_composite(eye_layer(W, H, *cr, lid_out=0.30, lid_in=0.02, inner_right=False))
    else:
        im.alpha_composite(eye_layer(W, H, *cl, 0, 0, inner_right=True, shut=True))
        im.alpha_composite(eye_layer(W, H, *cr, lid_out=0.12, lid_in=-0.16, inner_right=False))
    # lips pressed together, pulled up at one corner where the tip of his tongue pokes out (further at full stretch)
    L = Image.new('RGBA', (W * SS, H * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(L)
    big = level == 2
    tx, ty = (229, 287) if not big else (233, 291)
    tw, th = (12, 15) if not big else (15, 19)
    T = Image.new('RGBA', (W * SS, H * SS), (0, 0, 0, 0)); td = ImageDraw.Draw(T)
    td.ellipse(S(tx - tw - 3, ty - th - 3, tx + tw + 3, ty + th + 3), fill=MOUTH)
    td.ellipse(S(tx - tw + 1, ty - th + 1, tx + tw - 1, ty + th - 1), fill=TONGUE)
    td.line(S(tx, ty - th + 5, tx + 1, ty + th - 7), fill=(230, 110, 130, 255), width=3 * SS)
    T = T.rotate(28, center=(tx * SS, ty * SS), resample=Image.BICUBIC)
    d.line(S(170, 279, 186, 282, 202, 281, 216, 277, 226, 270), fill=MOUTH, width=10 * SS, joint='curve')
    for x, y in ((170, 279), (226, 270)): d.ellipse(S(x - 5, y - 5, x + 5, y + 5), fill=MOUTH)
    L.alpha_composite(T)
    im.alpha_composite(L.resize((W, H), Image.LANCZOS))
    canvas = Image.new('RGBA', (768, 1280), (0, 0, 0, 0)); canvas.alpha_composite(im, (192, 326))
    return canvas

if __name__ == '__main__':
    src, out = sys.argv[1], sys.argv[2]
    for lv in (1, 2):
        make(src, lv).save(os.path.join(out, 'face_focus%s.png' % ('' if lv == 1 else '2')))
