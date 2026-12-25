# More ideas for the app icon, drawn from the game's own pictures (the kid's dress-up parts, the goat's heads, the
# football) with the helpers in make_icon.py. Writes 1024 x 1024 squares to Tools/icon/options and a comparison sheet.
#   python Tools/icon/ideas.py [--art=...] [--out=...]
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance
HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, 'make_icon.py'), encoding='utf-8').read()
exec(src[:src.index("os.makedirs(OUT, exist_ok=True)")].replace("os.path.abspath(__file__)", "os.path.abspath(%r)" % os.path.join(HERE, 'make_icon.py')))

def goat(name): return Image.open(os.path.join(ART, 'goat', name + '.png')).convert('RGBA')
def gear(name): return Image.open(os.path.join(ART, 'gear', name + '.png')).convert('RGBA')

def face_look(dx, dy, mouth='open', lower_brow=True):
    """His face with the pupils moved by (dx, dy) from the middle of each eye (make_icon's face() only looks up)."""
    base = part('face_default').crop((FX, FY, FX + FW, FY + FH))
    a = np.array(base); yy, xx = np.mgrid[0:FH, 0:FW]
    if lower_brow:
        bx0, bx1, bh, drop = 215, 350, 48, 38
        brow = a[0:bh, bx0:bx1].copy(); a[0:bh, bx0:bx1] = 0
        dst = a[drop:drop + bh, bx0:bx1]; dst[brow[..., 3] > 0] = brow[brow[..., 3] > 0]
    for cx, cy, rx, ry in SC:
        m = ((xx - cx) / (rx + 5.0)) ** 2 + ((yy - cy) / (ry + 5.0)) ** 2 <= 1
        r, g = a[..., 0].astype(int), a[..., 1].astype(int)
        a[m & ~((r > 200) & (g < 170) & (g > 100) & (abs(r - g) > 60))] = 0
    if mouth != 'own': a[250:329, 130:270] = 0
    big = up(Image.fromarray(a, 'RGBA'))
    SS = 3; q = K * SS
    L = Image.new('RGBA', (FW * q, FH * q), (0, 0, 0, 0)); d = ImageDraw.Draw(L)
    def S(*v): return [x * q for x in v]
    for cx, cy, rx, ry in SC:
        d.ellipse(S(cx - rx, cy - ry, cx + rx, cy + ry), fill=WHITE)
        px, py = cx + dx, cy + dy
        d.ellipse(S(px - 37, py - 44, px + 37, py + 44), fill=EYE)
        d.ellipse(S(px - 26, py - 36, px + 4, py - 6), fill=WHITE)
        d.ellipse(S(px + 10, py + 10, px + 25, py + 25), fill=(235, 230, 232, 255))
    if mouth == 'open':
        cx, cy, rx, ry = 199, 288, 52, 41
        d.ellipse(S(cx - rx, cy - ry, cx + rx, cy + ry), fill=MOUTH)
        d.ellipse(S(cx - 30, cy + 6, cx + 30, cy + ry - 3), fill=TONGUE)
        d.rounded_rectangle(S(cx - 30, cy - ry + 6, cx - 4, cy - ry + 24), radius=4 * q, fill=WHITE)
        d.rounded_rectangle(S(cx + 2, cy - ry + 6, cx + 30, cy - ry + 24), radius=4 * q, fill=WHITE)
    elif mouth == 'smile':
        d.arc(S(199 - 50, 272 - 30, 199 + 50, 272 + 30), 18, 162, fill=MOUTH, width=11 * q)
    elif mouth == 'grit':                                   # a small worried line
        d.arc(S(199 - 34, 300 - 26, 199 + 34, 300 + 26), 200, 340, fill=MOUTH, width=10 * q)
    big.alpha_composite(L.resize((FW * K, FH * K), Image.LANCZOS))
    return big

def kid(dx=0, dy=-20, mouth='open', wear=None, glasses=None, hair='hair_kadash'):
    """His head (with head wear and glasses if asked) as a group for place()."""
    c = Image.new('RGBA', (768 * K, 1280 * K), (0, 0, 0, 0))
    if wear: c.alpha_composite(up(part('headwear_%s_back' % wear)))
    c.alpha_composite(up(part('head_base')))
    c.alpha_composite(up(part('hair_fringe' if wear else hair)))
    f = up(part('face_default').crop((FX, FY, FX + FW, FY + FH))) if dx is None else face_look(dx, dy, mouth)
    c.alpha_composite(f, (FX * K, FY * K))
    hb = up(part('head_base')).getbbox()
    if wear:
        c.alpha_composite(up(part('headwear_%s_front' % wear))); c.alpha_composite(up(part('headwear_agal')))
    if glasses: c.alpha_composite(up(part('glasses_' + glasses)))
    gb = c.getbbox()
    return c.crop(gb), ((hb[0] + hb[2]) / 2 - gb[0], (hb[1] + hb[3]) / 2 - gb[1]), hb[2] - hb[0]

def goat_group(name):
    im = goat(name); bb = im.getbbox(); im = im.crop(bb)
    return im, (im.width / 2, im.height / 2), im.width

def rays(out, sun, n=14, alpha=70, col=(255, 255, 255)):
    SS = 2; R = Image.new('L', (N * SS, N * SS), 0); d = ImageDraw.Draw(R); cx, cy = sun[0] * SS, sun[1] * SS
    for i in range(n):
        a0 = math.radians(i * 360 / n + 6); a1 = math.radians(i * 360 / n + 6 + 180 / n)
        d.polygon([(cx, cy), (cx + 3000 * math.cos(a0), cy + 3000 * math.sin(a0)), (cx + 3000 * math.cos(a1), cy + 3000 * math.sin(a1))], fill=alpha)
    R = R.resize((N, N), Image.LANCZOS).filter(ImageFilter.GaussianBlur(2))
    out.alpha_composite(Image.merge('RGBA', [Image.new('L', (N, N), c) for c in col] + [R]))

def gradient(top, bottom, sun=None, glow=(255, 244, 190)):
    a = np.zeros((N, N, 4), np.uint8); t = np.linspace(0, 1, N)[:, None]
    for i in range(3): a[..., i] = (top[i] * (1 - t) + bottom[i] * t).astype(np.uint8)
    a[..., 3] = 255
    out = Image.fromarray(a, 'RGBA')
    if sun:
        rays(out, sun)
        g = Image.new('L', (N, N), 0); ImageDraw.Draw(g).ellipse([sun[0] - 360, sun[1] - 360, sun[0] + 360, sun[1] + 360], fill=150)
        out.alpha_composite(Image.merge('RGBA', [Image.new('L', (N, N), c) for c in glow] + [g.filter(ImageFilter.GaussianBlur(110))]))
    return out

def idea(kind):
    if kind == 'both':
        # the kid and the goat cheek to cheek, both staring up at the one date: the whole game in a look
        out = background(sun=(512, 300)); d = ImageDraw.Draw(out)
        place(out, goat_group('head_excited'), 600, 760, 640, rot=-10)
        place(out, kid(8, -22, 'open'), 590, 320, 730, rot=6)
        put(out, date(320, -6), 540, 180)
        for (x, y, r) in ((800, 150, 34), (230, 130, 26), (930, 420, 22)): sparkle(d, x, y, r)
    elif kind == 'rivals':
        # a sky half and a sunset half, the kid on one side, the goat on the other, the date on the line between them
        out = gradient((255, 170, 70), (250, 96, 80)); sky = background(sun=(300, 300))
        m = Image.new('L', (N, N), 0); ImageDraw.Draw(m).polygon([(0, 0), (640, 0), (384, N), (0, N)], fill=255)
        out.paste(sky, (0, 0), m.filter(ImageFilter.GaussianBlur(1)))
        d = ImageDraw.Draw(out); d.line([(640, -10), (384, N + 10)], fill=(255, 255, 255, 255), width=22)
        place(out, kid(26, -6, 'grit'), 500, 280, 670, rot=8)
        place(out, goat_group('head_chomp'), 480, 770, 640, rot=-8)
        put(out, date(340, 14), 520, 250)
        for (x, y, r) in ((140, 170, 26), (900, 200, 30), (880, 900, 22)): sparkle(d, x, y, r)
    elif kind == 'peek':
        # bold and simple: one big date, and under it only his curls and his eyes looking up at it
        out = background(sun=(512, 380)); d = ImageDraw.Draw(out)
        for (x0, y0, x1, y1) in ((590, 30, 580, 110), (650, 60, 642, 120), (530, 10, 522, 70)):
            d.line([(x0, y0), (x1, y1)], fill=(255, 255, 255, 220), width=11)
        put(out, date(380, -10), 512, 250)
        place(out, kid(0, -24, 'own'), 800, 512, 836)
        for (x, y, r) in ((200, 200, 34), (840, 240, 40), (120, 520, 22), (920, 560, 24)): sparkle(d, x, y, r)
    elif kind == 'cool':
        # حمودي dressed up: شماغ وعقال and the star glasses, a date tossed in the air, on a warm evening sky
        out = gradient((255, 196, 92), (247, 120, 86), sun=(512, 380)); d = ImageDraw.Draw(out)
        place(out, kid(None, wear='shemagh', glasses='sun'), 620, 512, 690)
        put(out, date(220, 18), 800, 190); put(out, date(130, -24, GOLD), 190, 250)
        for (x, y, r) in ((300, 120, 26), (900, 420, 30), (110, 560, 22), (640, 90, 20)): sparkle(d, x, y, r)
    elif kind == 'thief':
        # the goat has the date and is delighted; the kid pops up behind, not delighted
        out = gradient((120, 205, 250), (190, 235, 255), sun=(560, 430)); d = ImageDraw.Draw(out)
        place(out, kid(30, -10, 'grit'), 560, 300, 760, rot=-8)
        g = goat_group('head_excited')
        place(out, g, 600, 690, 400, rot=8)
        put(out, date(240, 70), 700, 622)
        for (x, y, r) in ((170, 170, 30), (930, 200, 26), (120, 480, 20)): sparkle(d, x, y, r)
    return out

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    kinds = ['both', 'rivals', 'peek', 'cool', 'thief']
    ims = []
    for k in kinds:
        im = idea(k).convert('RGB'); im.save(os.path.join(OUT, 'icon_%s.png' % k)); ims.append(im)
    # the sheet: each idea large with rounded corners, and at home-screen size underneath
    W = 380; sheet = Image.new('RGB', (len(ims) * (W + 30) + 30, W + 190), (34, 36, 42))
    for i, im in enumerate(ims):
        for size, y in ((W, 30), (120, W + 50)):
            t = im.resize((size, size), Image.LANCZOS)
            mk = Image.new('L', (size * 4, size * 4), 0); ImageDraw.Draw(mk).rounded_rectangle([0, 0, size * 4 - 1, size * 4 - 1], radius=int(size * 4 * 0.225), fill=255)
            sheet.paste(t, (30 + i * (W + 30) + (0 if size == W else (W - size) // 2), y), mk.resize((size, size), Image.LANCZOS))
    sheet.save(os.path.join(OUT, 'ideas_sheet.png'))
    print('wrote', kinds)
