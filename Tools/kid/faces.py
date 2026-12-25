# The little kid's eating close-up (KidBust, the loader on the way to the map).
#
# The close-up was drawn for update 1.2's teen (Tools/teen/bust.py). When the little kid of 1.1 came back, it needed
# his face and his skin:
#   - seven faces (smirk, look, eager, aah, chew1, chew2, yum) made from his own face picture
#     (Resources/Art/shop/parts/face_default.png): the brows, nose and blush are kept, the eyes and mouth are redrawn;
#   - the teen's hands and forearms (kept in Tools/_archive/teen_1.2/loader) with the skin lightened to the kid's.
# Everything is written to Resources/Art/loader. The faces are 395 x 329 (manifest.json has that size, pivot at the
# middle); KidBust places them with the rectangle (105.7, 235.4, 235.1, 195.9) in the kit's concept units.
#
#   python Tools/kid/faces.py            (needs Pillow and numpy)
import glob, math, os
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
ART = os.path.join(ROOT, 'Assets', '_Game', 'Resources', 'Art')
TEEN = os.path.join(ROOT, 'Tools', '_archive', 'teen_1.2', 'loader')
OUT = os.path.join(ART, 'loader')

SS = 4
base = Image.open(os.path.join(ART, 'shop', 'parts', 'face_default.png')).convert('RGBA').crop((192, 326, 587, 655))
W, H = base.size
EYE = (36, 26, 32, 255); MOUTH = (124, 39, 53, 255); TONGUE = (255, 141, 159, 255); WHITE = (255, 255, 255, 255)
SC = [(101, 158, 58, 72), (285, 153, 58, 71)]          # the whites of his eyes: centre x, y and radii

def clear_eyes(im):
    a = np.array(im); yy, xx = np.mgrid[0:H, 0:W]
    for cx, cy, rx, ry in SC:
        m = ((xx - cx) / (rx + 5.0)) ** 2 + ((yy - cy) / (ry + 5.0)) ** 2 <= 1
        r, g = a[..., 0].astype(int), a[..., 1].astype(int)
        blush = (r > 200) & (g < 170) & (g > 100) & (abs(r - g) > 60)
        a[m & ~blush] = 0
    return Image.fromarray(a, 'RGBA')

def clear(im, box):
    a = np.array(im); x0, y0, x1, y1 = box; a[y0:y1, x0:x1] = 0; return Image.fromarray(a, 'RGBA')

def layer(fn):
    L = Image.new('RGBA', (W * SS, H * SS), (0, 0, 0, 0)); fn(ImageDraw.Draw(L)); return L.resize((W, H), Image.LANCZOS)

def S(*v): return [x * SS for x in v]

def eyes_open(d, dx=0, dy=0):
    for cx, cy, rx, ry in SC:
        d.ellipse(S(cx - rx, cy - ry, cx + rx, cy + ry), fill=WHITE)
        px, py = cx + 12 + dx, cy + 6 + dy
        d.ellipse(S(px - 37, py - 46, px + 37, py + 46), fill=EYE)
        d.ellipse(S(px - 30, py - 36, px - 2, py - 8), fill=WHITE)
        d.ellipse(S(px + 10, py + 12, px + 24, py + 26), fill=(225, 220, 222, 255))

def eyes_happy(d):
    for cx, cy, rx, ry in SC:
        cy += 14
        d.arc(S(cx - 44, cy - 34, cx + 44, cy + 54), 200, 340, fill=EYE, width=14 * SS)
        for ang in (200, 340):
            ex = cx + 44 * math.cos(math.radians(ang)) * 0.84; ey = cy + 10 + 44 * math.sin(math.radians(ang)) * 0.84
            d.ellipse(S(ex - 7, ey - 7, ex + 7, ey + 7), fill=EYE)

def smile(d, cx=199, cy=272, w=46, h=24, wd=10):
    d.arc(S(cx - w, cy - h, cx + w, cy + h), 20, 160, fill=MOUTH, width=wd * SS)

def mouth_open(d, cx=199, cy=290, rx=46, ry=38):
    d.ellipse(S(cx - rx, cy - ry, cx + rx, cy + ry), fill=MOUTH)
    d.ellipse(S(cx - 26, cy + 6, cx + 26, cy + ry - 3), fill=TONGUE)
    d.rounded_rectangle(S(cx - 28, cy - ry + 6, cx - 4, cy - ry + 22), radius=4 * SS, fill=WHITE)
    d.rounded_rectangle(S(cx + 2, cy - ry + 6, cx + 28, cy - ry + 22), radius=4 * SS, fill=WHITE)

def chew(d, side):
    cx = 199 + side * 14
    d.arc(S(cx - 28, 262, cx + 28, 294), 15, 165, fill=MOUTH, width=10 * SS)
    bx = 199 + side * 92
    d.ellipse(S(bx - 34, 252, bx + 34, 304), fill=(243, 135, 124, 80))      # the cheek puffs on the side he chews

def tongue_out(d):
    smile(d, 199, 270, 48, 26)
    d.ellipse(S(212, 284, 246, 320), fill=TONGUE); d.line(S(229, 290, 229, 308), fill=(230, 110, 130, 255), width=3 * SS)

MOUTHBOX = (130, 250, 270, 329)
def make(name, eyes, mouth, keep=False):
    im = base
    if not keep: im = clear(clear_eyes(im), MOUTHBOX)
    out = Image.alpha_composite(im, layer(lambda d: (eyes and eyes(d), mouth and mouth(d))))
    out.save(os.path.join(OUT, 'face_%s.png' % name))

os.makedirs(OUT, exist_ok=True)
make('smirk', None, None, True)                                   # his own face, as it is
make('look', lambda d: eyes_open(d, 4, 14), lambda d: smile(d))   # eyes down at the basket
make('eager', lambda d: eyes_open(d, 4, 14), tongue_out)
make('aah', lambda d: eyes_open(d, -6, -4), lambda d: mouth_open(d))
make('chew1', eyes_happy, lambda d: chew(d, -1))
make('chew2', eyes_happy, lambda d: chew(d, 1))
make('yum', eyes_happy, lambda d: mouth_open(d, 199, 286, 40, 30))

# the teen's hands and forearms in the little kid's skin: (217,155,110) -> (232,171,128), shade (192,127,85) -> (207,143,103)
for p in sorted(glob.glob(os.path.join(TEEN, 'hand_*.png')) + glob.glob(os.path.join(TEEN, 'arm_fore_*.png'))):
    a = np.array(Image.open(p).convert('RGBA')).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    skin = (r > g + 25) & (g > b + 20) & (r > 150) & (r < 235) & (b < 150)
    a[..., 0] = np.where(skin, np.minimum(255, r + 15), r); a[..., 1] = np.where(skin, g + 16, g); a[..., 2] = np.where(skin, b + 18, b)
    Image.fromarray(a.astype(np.uint8), 'RGBA').save(os.path.join(OUT, os.path.basename(p)))
print('wrote 7 faces and the hands and forearms to', OUT)
