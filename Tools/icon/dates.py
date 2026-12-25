# The cartoon date (four looks) and the two icon ideas it was tried on ("both" and "rivals").
#   python Tools/icon/dates.py                  the comparison sheet in Tools/icon/options
#   python Tools/icon/dates.py cluster          and the game's icons from "both" with that date
# THE ICON IN USE: "both" with the cluster (the kid and the goat looking up at three dates on a strand).
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, 'ideas.py'), encoding='utf-8').read()
exec(src[:src.index("if __name__ == '__main__':")].replace("os.path.abspath(__file__)", "os.path.abspath(%r)" % os.path.join(HERE, 'ideas.py')))

LOOKS = {
    # body colour, shadow side, highlight tint
    'red':   ((226, 52, 62), (150, 22, 44), (255, 150, 140)),       # بسر: fresh and red, the game's own date
    'tamr':  ((150, 78, 36), (84, 36, 18), (236, 170, 110)),        # تمر: ripe, brown and wrinkled
    'gold':  ((244, 178, 48), (198, 112, 20), (255, 232, 150)),     # سكري: golden
}

FLAT = {
    # body, shadow side, highlight, crease line
    'red':  ((238, 70, 86), (196, 38, 62), (255, 150, 150), (176, 30, 54)),      # بسر: the game's own red
    'tamr': ((170, 94, 50), (124, 60, 30), (222, 150, 96), (104, 48, 24)),       # تمر: ripe and brown
    'gold': ((250, 184, 52), (224, 136, 28), (255, 226, 130), (204, 118, 20)),   # golden
}

def date2(h, tilt=0, look='red'):
    """A cartoon date in the game's flat style: a long rounded body in one colour with a shadow side, one shine, two
    crease lines, the pale cap and a bit of stalk. look: 'red', 'tamr', 'gold', or 'rutab' (golden top, brown tip)."""
    SS = 4; w = int(h * 0.54); W, H = w * SS, h * SS
    cx, cy, a, b = W * 0.5, H * 0.575, W * 0.42, H * 0.41
    pts = []
    for i in range(240):
        t = 2 * math.pi * i / 240; c, s_ = math.cos(t), math.sin(t)
        x = a * abs(c) ** (2 / 2.25) * (1 if c >= 0 else -1); y = b * abs(s_) ** (2 / 2.25) * (1 if s_ >= 0 else -1)
        pts.append((cx + x * (1 - 0.10 * y / b), cy + y))                 # a little narrower at the tip
    M = Image.new('L', (W, H), 0); ImageDraw.Draw(M).polygon(pts, fill=255)
    lit = Image.new('L', (W, H), 0); lit.paste(M, (-int(W * 0.13), -int(H * 0.012)))          # the body, minus a crescent on the right
    lit = Image.fromarray(np.minimum(np.array(lit), np.array(M)))
    def flat(col, mask):
        im = Image.new('RGBA', (W, H), col + (255,)); im.putalpha(mask); return im
    looks = [(look, None)] if look != 'rutab' else [('gold', None), ('tamr', 'tip')]
    out = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    for lk, part_ in looks:
        base, dark, light, line = FLAT[lk]
        layer = Image.new('RGBA', (W, H), (0, 0, 0, 0))
        layer.alpha_composite(flat(dark, M)); layer.alpha_composite(flat(base, lit))
        d = ImageDraw.Draw(layer)
        for (x0, x1, a0, a1) in ((0.40, 0.92, -38, 38), (0.10, 0.60, -30, 30)):               # two crease lines
            d.arc([W * (x0 - 0.42), H * 0.30, W * x1 - W * 0.30 + W * 0.30, H * 0.86], a0, a1, fill=line + (255,), width=int(W * 0.035))
        d.rounded_rectangle([W * 0.215, H * 0.30, W * 0.325, H * 0.62], radius=int(W * 0.055), fill=light + (255,))   # the shine
        d.ellipse([W * 0.225, H * 0.66, W * 0.315, H * 0.715], fill=light + (255,))
        if part_ == 'tip':
            # only the lower half, with a wavy edge like a half-ripe date
            wave = [(0, H)] + [(W * i / 40.0, H * (0.56 + 0.035 * math.sin(i / 40.0 * math.pi * 3.0))) for i in range(41)] + [(W, H)]
            cut = Image.new('L', (W, H), 0); ImageDraw.Draw(cut).polygon(wave, fill=255)
            layer.putalpha(Image.fromarray(np.minimum(np.array(layer)[..., 3], np.array(cut))))
        else:
            layer.putalpha(Image.fromarray(np.minimum(np.array(layer)[..., 3], np.array(M))))
        out.alpha_composite(layer)
    out.putalpha(Image.fromarray(np.minimum(np.array(out)[..., 3], np.array(M))))
    d = ImageDraw.Draw(out); top = cy - b
    stalk = (176, 128, 70, 255)
    d.line([(cx, top + H * 0.02), (cx + W * 0.08, H * 0.02)], fill=stalk, width=int(W * 0.075))
    d.ellipse([cx + W * 0.08 - W * 0.0375, H * 0.02 - W * 0.0375, cx + W * 0.08 + W * 0.0375, H * 0.02 + W * 0.0375], fill=stalk)
    cap, capl = (236, 200, 142, 255), (250, 226, 178, 255)
    for dx in (-0.15, 0.0, 0.15): d.ellipse([cx + W * (dx - 0.10), top + H * 0.012, cx + W * (dx + 0.10), top + H * 0.085], fill=cap)
    d.ellipse([cx - W * 0.21, top - H * 0.022, cx + W * 0.21, top + H * 0.058], fill=cap)
    d.ellipse([cx - W * 0.14, top - H * 0.012, cx + W * 0.04, top + H * 0.022], fill=capl)
    im = out.resize((w, h), Image.LANCZOS)
    return im.rotate(tilt, expand=True, resample=Image.BICUBIC) if tilt else im

def cluster(h):
    """Three dates on a strand, as they hang on the palm: golden, red and ripe."""
    W = int(h * 1.0); im = Image.new('RGBA', (W, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    stalk = (176, 128, 60, 255)
    d.line([(W * 0.50, 0), (W * 0.50, h * 0.14)], fill=stalk, width=int(h * 0.045))
    for (x1, y1) in ((W * 0.24, h * 0.33), (W * 0.50, h * 0.36), (W * 0.76, h * 0.33)):
        d.line([(W * 0.50, h * 0.13), (x1, y1)], fill=stalk, width=int(h * 0.032))
    d.ellipse([W * 0.50 - h * 0.035, h * 0.10, W * 0.50 + h * 0.035, h * 0.17], fill=stalk)
    for look, x, y, tilt, hh in (('gold', 0.22, 0.60, 14, 0.62), ('tamr', 0.78, 0.60, -14, 0.62), ('red', 0.50, 0.655, 0, 0.66)):
        dt = date2(int(h * hh), tilt, look)
        im.alpha_composite(dt, (int(W * x - dt.width / 2), int(h * y - dt.height / 2)))
    return im

def the_date(kind, h, tilt):
    return cluster(int(h * 1.12)) if kind == 'cluster' else date2(h, tilt, kind)

def both(kind, canvas=None, scale=1.0):
    """The kid and the goat cheek to cheek, both looking up at the date(s). With a canvas it is drawn on that
    (transparent) picture, shrunk by `scale` about the middle, for the round icon and Android's front layer."""
    out = canvas if canvas is not None else background(sun=(512, 300)); d = ImageDraw.Draw(out)
    def P(x, y): return (512 + (x - 512) * scale, 512 + (y - 512) * scale)
    place(out, goat_group('head_excited'), 570, *P(768, 650), rot=-10, scale=scale)
    place(out, kid(8, -22, 'open'), 560, *P(345, 735), rot=6, scale=scale)
    put(out, the_date(kind, int(380 * scale), -8), *P(545, 200))
    for (x, y, r) in ((800, 150, 34), (230, 130, 26), (930, 420, 22)): sparkle(d, *P(x, y), r * scale)
    return out

def rivals(kind):
    out = gradient((255, 170, 70), (250, 96, 80)); sky = background(sun=(300, 300))
    m = Image.new('L', (N, N), 0); ImageDraw.Draw(m).polygon([(0, 0), (640, 0), (384, N), (0, N)], fill=255)
    out.paste(sky, (0, 0), m.filter(ImageFilter.GaussianBlur(1)))
    d = ImageDraw.Draw(out); d.line([(640, -10), (384, N + 10)], fill=(255, 255, 255, 255), width=22)
    place(out, kid(26, -6, 'grit'), 500, 280, 670, rot=8)
    place(out, goat_group('head_chomp'), 480, 770, 640, rot=-8)
    put(out, the_date(kind, 400, 14), 520, 260)
    for (x, y, r) in ((140, 170, 26), (900, 200, 30), (880, 900, 22)): sparkle(d, x, y, r)
    return out

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    kinds = ['red', 'tamr', 'rutab', 'cluster']
    # the dates alone, then the two icons with each
    W = 330; pad = 26
    sheet = Image.new('RGB', (4 * (W + pad) + pad + 60, 3 * (W + pad) + pad), (34, 36, 42)); sd = ImageDraw.Draw(sheet)
    for i, k in enumerate(kinds):
        tile = Image.new('RGBA', (W, W), (236, 244, 250, 255))
        dt = the_date(k, 250, 0); tile.alpha_composite(dt, ((W - dt.width) // 2, (W - dt.height) // 2))
        mk = Image.new('L', (W * 4, W * 4), 0); ImageDraw.Draw(mk).rounded_rectangle([0, 0, W * 4 - 1, W * 4 - 1], radius=int(W * 4 * 0.12), fill=255)
        sheet.paste(tile.convert('RGB'), (60 + pad + i * (W + pad), pad), mk.resize((W, W), Image.LANCZOS))
        for row, fn in ((1, both), (2, rivals)):
            im = fn(k).convert('RGB'); im.save(os.path.join(OUT, 'icon_%s_%s.png' % (fn.__name__, k)))
            mk2 = Image.new('L', (W * 4, W * 4), 0); ImageDraw.Draw(mk2).rounded_rectangle([0, 0, W * 4 - 1, W * 4 - 1], radius=int(W * 4 * 0.225), fill=255)
            sheet.paste(im.resize((W, W), Image.LANCZOS), (60 + pad + i * (W + pad), pad + row * (W + pad)), mk2.resize((W, W), Image.LANCZOS))
    sheet.save(os.path.join(OUT, 'date_variants.png'))
    print('wrote', kinds)
    if args:
        # the chosen icon as the game's four files (see make_icon.py for what each is)
        kind = args[0]; os.makedirs(ICONS, exist_ok=True)
        both(kind).convert('RGB').save(os.path.join(ICONS, 'app_icon.png'))
        rnd = both(kind, canvas=background(sun=(512, 300)), scale=0.9)
        mask = Image.new('L', (N * 2, N * 2), 0); ImageDraw.Draw(mask).ellipse([0, 0, N * 2 - 1, N * 2 - 1], fill=255)
        rnd.putalpha(mask.resize((N, N), Image.LANCZOS)); rnd.save(os.path.join(ICONS, 'app_icon_round.png'))
        background(sun=(512, 300)).convert('RGB').save(os.path.join(ICONS, 'icon_bg.png'))
        both(kind, canvas=Image.new('RGBA', (N, N), (0, 0, 0, 0)), scale=0.58).save(os.path.join(ICONS, 'icon_fg.png'))
        print('wrote app_icon, app_icon_round, icon_bg and icon_fg (both, %s) to' % kind, ICONS)
