# The app icon: حمودي's face and dates, on the title screen's sunny sky.
#
# Draws three ideas from the game's own pictures (his head, hair and face from the dress-up parts, the title screen's
# sky) plus dates drawn here in the style of the game's red date:
#   catch   he looks up, mouth wide open, as a big date drops toward him (the game in one picture)
#   crown   a date has landed on his curls and he is looking up at it
#   yum     eyes shut, a date in his mouth
# The three are written as 1024 x 1024 squares to Tools/icon/options. Name one to make it the game's icon
# (Assets/_Game/Art/Icon: app_icon, app_icon_round, icon_bg, icon_fg, which PrototypeSetup gives to the builds):
#   python Tools/icon/make_icon.py            the three ideas only
#   python Tools/icon/make_icon.py catch      and the icons from that idea        (needs Pillow and numpy)
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
ART = os.path.join(ROOT, 'Assets', '_Game', 'Resources', 'Art')
ICONS = os.path.join(ROOT, 'Assets', '_Game', 'Art', 'Icon')
OUT = os.path.join(HERE, 'options')
args = [a for a in sys.argv[1:] if not a.startswith('--')]
for a in sys.argv[1:]:
    if a.startswith('--art='): ART = a[6:]
    if a.startswith('--icons='): ICONS = a[8:]
    if a.startswith('--out='): OUT = a[6:]
BG = os.path.join(ART, 'title', 'background.png')
N = 1024

def part(name): return Image.open(os.path.join(ART, 'shop', 'parts', name + '.png')).convert('RGBA')

# ------------------------------------------------------------------ his head, at twice the dress-up canvas
K = 2
FX, FY, FW, FH = 192, 326, 395, 329           # the face picture's box on the 768 x 1280 canvas
EYE = (36, 26, 32, 255); MOUTH = (124, 39, 53, 255); TONGUE = (255, 141, 159, 255); WHITE = (255, 255, 255, 255)
SC = [(101, 158, 58, 72), (285, 153, 58, 71)]

def up(im): return im.resize((im.width * K, im.height * K), Image.LANCZOS)

def face(eyes, mouth):
    base = part('face_default').crop((FX, FY, FX + FW, FY + FH))
    a = np.array(base); yy, xx = np.mgrid[0:FH, 0:FW]
    # his raised eyebrow (the one on the right of the picture) sits so high that it lands on the curls, black on black,
    # and looked missing on the icon: bring it down level with the other one, onto his forehead
    bx0, bx1, bh, drop = 215, 350, 48, 38
    brow = a[0:bh, bx0:bx1].copy(); a[0:bh, bx0:bx1] = 0
    dst = a[drop:drop + bh, bx0:bx1]; dst[brow[..., 3] > 0] = brow[brow[..., 3] > 0]
    if eyes != 'own':
        for cx, cy, rx, ry in SC:
            m = ((xx - cx) / (rx + 5.0)) ** 2 + ((yy - cy) / (ry + 5.0)) ** 2 <= 1
            r, g = a[..., 0].astype(int), a[..., 1].astype(int)
            a[m & ~((r > 200) & (g < 170) & (g > 100) & (abs(r - g) > 60))] = 0
    if mouth != 'own': a[250:329, 130:270] = 0
    big = up(Image.fromarray(a, 'RGBA'))
    SS = 3; q = K * SS
    L = Image.new('RGBA', (FW * q, FH * q), (0, 0, 0, 0)); d = ImageDraw.Draw(L)
    def S(*v): return [x * q for x in v]
    if eyes in ('up', 'cross'):
        for i, (cx, cy, rx, ry) in enumerate(SC):
            d.ellipse(S(cx - rx, cy - ry, cx + rx, cy + ry), fill=WHITE)
            px = cx + (0 if eyes == 'up' else (10 if i == 0 else -10)); py = cy - 20
            d.ellipse(S(px - 37, py - 44, px + 37, py + 44), fill=EYE)
            d.ellipse(S(px - 26, py - 36, px + 4, py - 6), fill=WHITE)                    # a big sparkle
            d.ellipse(S(px + 10, py + 10, px + 25, py + 25), fill=(235, 230, 232, 255))
    elif eyes == 'happy':
        for cx, cy, rx, ry in SC:
            cy += 14
            d.arc(S(cx - 44, cy - 34, cx + 44, cy + 54), 200, 340, fill=EYE, width=14 * q)
            for ang in (200, 340):
                ex = cx + 44 * math.cos(math.radians(ang)) * 0.84; ey = cy + 10 + 44 * math.sin(math.radians(ang)) * 0.84
                d.ellipse(S(ex - 7, ey - 7, ex + 7, ey + 7), fill=EYE)
    if mouth == 'open':
        cx, cy, rx, ry = 199, 288, 52, 41
        d.ellipse(S(cx - rx, cy - ry, cx + rx, cy + ry), fill=MOUTH)
        d.ellipse(S(cx - 30, cy + 6, cx + 30, cy + ry - 3), fill=TONGUE)
        d.rounded_rectangle(S(cx - 30, cy - ry + 6, cx - 4, cy - ry + 24), radius=4 * q, fill=WHITE)
        d.rounded_rectangle(S(cx + 2, cy - ry + 6, cx + 30, cy - ry + 24), radius=4 * q, fill=WHITE)
    elif mouth == 'smile':
        d.arc(S(199 - 50, 272 - 30, 199 + 50, 272 + 30), 18, 162, fill=MOUTH, width=11 * q)
    big.alpha_composite(L.resize((FW * K, FH * K), Image.LANCZOS))
    return big

def head(eyes='own', mouth='own'):
    c = Image.new('RGBA', (768 * K, 1280 * K), (0, 0, 0, 0))
    c.alpha_composite(up(part('head_base'))); c.alpha_composite(up(part('hair_kadash')))
    c.alpha_composite(face(eyes, mouth), (FX * K, FY * K))
    return c.crop(c.getbbox())

# ------------------------------------------------------------------ a date, in the style of the game's red one
def date(h, tilt=0, colours=((238, 70, 86), (196, 38, 62), (255, 138, 142))):
    base, dark, light = colours
    SS = 3; w = int(h * 0.62); W, H = w * SS, h * SS
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    body = [W * 0.08, H * 0.13, W * 0.92, H * 0.985]
    d.ellipse(body, fill=dark + (255,))
    d.ellipse([W * 0.08, H * 0.13, W * 0.80, H * 0.955], fill=base + (255,))                       # the lit side
    d.ellipse([W * 0.20, H * 0.26, W * 0.40, H * 0.70], fill=light + (255,))                       # a long highlight
    d.ellipse([W * 0.24, H * 0.30, W * 0.33, H * 0.42], fill=(255, 255, 255, 230))                 # and a glint
    for x0 in (0.56, 0.70):                                                                        # two soft wrinkles
        d.arc([W * (x0 - 0.30), H * 0.30, W * x0, H * 0.86], -40, 40, fill=dark + (150,), width=int(W * 0.022))
    cap = [(W * 0.30, H * 0.17), (W * 0.36, H * 0.045), (W * 0.50, H * 0.0), (W * 0.64, H * 0.045), (W * 0.70, H * 0.17), (W * 0.5, H * 0.235)]
    d.polygon(cap, fill=(236, 200, 142, 255)); d.ellipse([W * 0.30, H * 0.10, W * 0.70, H * 0.245], fill=(236, 200, 142, 255))
    d.ellipse([W * 0.36, H * 0.03, W * 0.64, H * 0.13], fill=(250, 226, 178, 255))
    d.arc([W * 0.30, H * 0.10, W * 0.70, H * 0.245], 10, 170, fill=(196, 150, 96, 255), width=int(W * 0.02))
    im = im.resize((w, h), Image.LANCZOS)
    return im.rotate(tilt, expand=True, resample=Image.BICUBIC) if tilt else im

GOLD = ((250, 176, 44), (214, 124, 22), (255, 224, 130))
BROWN = ((150, 74, 40), (104, 44, 24), (206, 128, 80))

def shadow(im, blur=14, alpha=110, dy=10):
    sh = Image.new('RGBA', (im.width + 4 * blur, im.height + 4 * blur), (0, 0, 0, 0))
    a = np.array(im)[..., 3].astype(np.float32) * alpha / 255
    s = np.zeros((sh.height, sh.width, 4), np.uint8); s[..., 0] = 60; s[..., 1] = 30; s[..., 2] = 20
    s[2 * blur:2 * blur + im.height, 2 * blur:2 * blur + im.width, 3] = a.astype(np.uint8)
    return Image.fromarray(s, 'RGBA').filter(ImageFilter.GaussianBlur(blur)), (-2 * blur, -2 * blur + dy)

def put(dst, im, cx, cy, sh=True):
    x, y = int(cx - im.width / 2), int(cy - im.height / 2)
    if sh:
        s, (ox, oy) = shadow(im)
        dst.alpha_composite(s, (max(0, x + ox), max(0, y + oy)), (max(0, -(x + ox)), max(0, -(y + oy))))
    dst.alpha_composite(im, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))

def sparkle(d, cx, cy, r, col=(255, 255, 255, 255)):
    k = 0.22
    d.polygon([(cx, cy - r), (cx + r * k, cy - r * k), (cx + r, cy), (cx + r * k, cy + r * k), (cx, cy + r), (cx - r * k, cy + r * k), (cx - r, cy), (cx - r * k, cy - r * k)], fill=col)

def background(sun=(512, 330)):
    src = Image.open(BG).convert('RGB')
    sq = src.crop((73, 60, 1097, 1084)).resize((N, N), Image.LANCZOS)                # the sky, the sun and the palms' tops
    sq = ImageEnhance.Color(sq).enhance(1.25); sq = ImageEnhance.Contrast(sq).enhance(1.06)
    out = sq.convert('RGBA')
    SS = 2; R = Image.new('L', (N * SS, N * SS), 0); d = ImageDraw.Draw(R)            # a burst of rays behind his head
    cx, cy = sun[0] * SS, sun[1] * SS
    for i in range(14):
        a0 = math.radians(i * 360 / 14 + 6); a1 = math.radians(i * 360 / 14 + 6 + 11)
        d.polygon([(cx, cy), (cx + 3000 * math.cos(a0), cy + 3000 * math.sin(a0)), (cx + 3000 * math.cos(a1), cy + 3000 * math.sin(a1))], fill=70)
    R = R.resize((N, N), Image.LANCZOS).filter(ImageFilter.GaussianBlur(2))
    out.alpha_composite(Image.merge('RGBA', [Image.new('L', (N, N), 255)] * 3 + [R]))
    glow = Image.new('L', (N, N), 0); ImageDraw.Draw(glow).ellipse([sun[0] - 380, sun[1] - 380, sun[0] + 380, sun[1] + 380], fill=120)
    out.alpha_composite(Image.merge('RGBA', [Image.new('L', (N, N), 255), Image.new('L', (N, N), 244), Image.new('L', (N, N), 190), glow.filter(ImageFilter.GaussianBlur(120))]))
    return out

def group(eyes, mouth, extra=None):
    """His head on the doubled dress-up canvas, plus anything that belongs to it (a date on his hair, one in his mouth):
    the cropped picture, where the head's middle is in it, and the head's width."""
    c = Image.new('RGBA', (768 * K, 1280 * K), (0, 0, 0, 0))
    c.alpha_composite(up(part('head_base'))); c.alpha_composite(up(part('hair_kadash')))
    c.alpha_composite(face(eyes, mouth), (FX * K, FY * K))
    hb = c.getbbox()
    if extra: extra(c, hb)
    gb = c.getbbox()
    return c.crop(gb), ((hb[0] + hb[2]) / 2 - gb[0], (hb[1] + hb[3]) / 2 - gb[1]), hb[2] - hb[0]

def place(out, g, width, cx, cy, rot=0.0, scale=1.0):
    """Put a group on the icon: its head `width` wide, the head's middle at (cx, cy), turned by rot degrees."""
    im, hc, hw = g
    k = width / hw * scale
    im = im.resize((max(1, int(im.width * k)), max(1, int(im.height * k))), Image.LANCZOS)
    R = 1500
    sq = Image.new('RGBA', (2 * R, 2 * R), (0, 0, 0, 0))
    sq.alpha_composite(im, (int(R - hc[0] * k), int(R - hc[1] * k)))
    if rot: sq = sq.rotate(rot, resample=Image.BICUBIC)
    bb = sq.getbbox(); cut = sq.crop(bb)
    put(out, cut, cx - R + (bb[0] + bb[2]) / 2, cy - R + (bb[1] + bb[3]) / 2)

MOUTH_AT = ((FX + 199) * K, (FY + 286) * K)        # the middle of his mouth on the doubled canvas

def on_hair(c, hb):
    d8 = date(int(250 * K * 0.95), -8)
    c.alpha_composite(d8, (int((hb[0] + hb[2]) / 2 - d8.width / 2 + 10 * K), max(0, int(hb[1] - d8.height * 0.80))))

def in_mouth(c, hb):
    d8 = date(int(190 * K * 0.95), 62)
    c.alpha_composite(d8, (int(MOUTH_AT[0] - d8.width * 0.30), int(MOUTH_AT[1] - d8.height * 0.56)))

def compose(kind, canvas=None, scale=1.0, centre=(512, 512)):
    """One idea. With canvas None it is drawn on the sky; otherwise on the given (transparent) canvas, shrunk by
    `scale` about the icon's middle, for the layered Android icon."""
    out = canvas if canvas is not None else background()
    d = ImageDraw.Draw(out)
    def P(x, y): return (centre[0] + (x - 512) * scale, centre[1] + (y - 512) * scale)
    def D(h, tilt, x, y, col=None):
        put(out, date(int(h * scale), tilt, col) if col else date(int(h * scale), tilt), *P(x, y))
    def SP(x, y, r, col=(255, 255, 255, 255)): sparkle(d, *P(x, y), r * scale, col)
    if kind == 'catch':
        for (x0, y0, x1, y1) in ((560, 10, 548, 80), (610, 0, 600, 60), (512, 30, 504, 84)):        # it is falling
            d.line([P(x0, y0), P(x1, y1)], fill=(255, 255, 255, 215), width=max(2, int(9 * scale)))
        place(out, group('up', 'open'), 700, *P(512, 676), rot=-4, scale=scale)
        D(240, -12, 566, 156)
        D(130, 24, 120, 250); D(120, -28, 912, 330, GOLD)
        SP(760, 120, 36); SP(290, 110, 24, (255, 240, 170, 255)); SP(940, 560, 26); SP(80, 520, 20)
    elif kind == 'crown':
        place(out, group('cross', 'own', on_hair), 690, *P(512, 706), scale=scale)
        D(120, 26, 118, 330); D(120, -26, 908, 350, GOLD)
        SP(700, 110, 40); SP(318, 150, 26, (255, 240, 170, 255)); SP(790, 250, 22); SP(90, 560, 20)
    else:
        place(out, group('happy', 'smile', in_mouth), 700, *P(500, 628), rot=5, scale=scale)
        D(140, 20, 150, 160); D(150, -24, 880, 170, GOLD)
        SP(300, 90, 24); SP(930, 430, 28); SP(520, 70, 26, (255, 240, 170, 255)); SP(70, 470, 20)
    return out

os.makedirs(OUT, exist_ok=True)
for kind in ('catch', 'crown', 'yum'):
    compose(kind).convert('RGB').save(os.path.join(OUT, 'icon_%s.png' % kind))
print('wrote the three ideas to', OUT)
if args:
    # the chosen idea as the game's icons: the square one, a round one, and Android's two layers (sky behind, his head and
    # the dates in front, kept inside the middle of the picture, which is all a round or squircle mask is sure to show)
    kind = args[0]
    os.makedirs(ICONS, exist_ok=True)
    compose(kind).convert('RGB').save(os.path.join(ICONS, 'app_icon.png'))
    rnd = compose(kind, canvas=background(), scale=0.9)
    mask = Image.new('L', (N * 2, N * 2), 0); ImageDraw.Draw(mask).ellipse([0, 0, N * 2 - 1, N * 2 - 1], fill=255)
    rnd.putalpha(mask.resize((N, N), Image.LANCZOS)); rnd.save(os.path.join(ICONS, 'app_icon_round.png'))
    background().convert('RGB').save(os.path.join(ICONS, 'icon_bg.png'))
    compose(kind, canvas=Image.new('RGBA', (N, N), (0, 0, 0, 0)), scale=0.58).save(os.path.join(ICONS, 'icon_fg.png'))
    print('wrote app_icon, app_icon_round, icon_bg and icon_fg (%s) to' % kind, ICONS)
