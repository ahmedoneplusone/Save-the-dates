# The Flash kick's three pictures (KidView in Kid.cs shows them while the balls leave his foot):
#   shop/parts/kick_leg.png    his kicking leg from the knee down: a trouser leg that fades in below the knee (so it seems
#                              to come out from under the hem) and his trainer, taken from the body picture and turned so
#                              the toe points at the ball. 200 x 176, pivot at the knee (76 from the left, 26 from the top)
#   shop/parts/kick_smear.png  what the leg looks like going far too fast: an arc of trouser, shoe and sole with speed
#                              lines, over a warm haze. 440 x 440, pivot (the knee) in the middle
#   shop/parts/kick_bolt.png   a little bolt of lightning. 150 x 60, pivot in the middle
# manifest.json has their sizes and pivots. Angles are measured from straight down, positive forward and up.
#
#   python Tools/kid/flash_kick.py       (needs Pillow and numpy)
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
PARTS = os.path.join(ROOT, 'Assets', '_Game', 'Resources', 'Art', 'shop', 'parts')

def sstep(e0, e1, v):
    t = np.clip((v - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)

# ---- the leg
body = Image.open(os.path.join(PARTS, 'body_white.png')).convert('RGBA')
shoe = body.crop((228, 1118, 390, 1216))                               # his standing trainer, with a bit of leg above it
a = np.array(shoe); r, g, b = a[..., 0].astype(int), a[..., 1].astype(int), a[..., 2].astype(int)
a[(abs(r - 225) < 8) & (abs(g - 229) < 8) & (abs(b - 240) < 8)] = 0     # without the leg
shoe = Image.fromarray(a, 'RGBA').transpose(Image.FLIP_LEFT_RIGHT); shoe = shoe.crop(shoe.getbbox())
W, H, SS = 200, 176, 4
L = Image.new('RGBA', (W * SS, H * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(L)
d.rounded_rectangle([44 * SS, 0, 108 * SS, 110 * SS], radius=30 * SS, fill=(225, 229, 240, 255))
d.rectangle([44 * SS, 40 * SS, 108 * SS, 110 * SS], fill=(225, 229, 240, 255))
d.rectangle([44 * SS, 40 * SS, 58 * SS, 110 * SS], fill=(210, 216, 231, 255))      # the shade down the back of the leg
L = L.resize((W, H), Image.LANCZOS)
L.alpha_composite(shoe, (22, H - shoe.height))
a = np.array(L).astype(np.float32)
yy = np.repeat(np.arange(H, dtype=np.float32)[:, None], W, axis=1)
ramp = sstep(44.0, 104.0, yy)
r, g, b = a[..., 0], a[..., 1], a[..., 2]
trouser = (np.abs(r - 218) < 14) & (np.abs(g - 223) < 12) & (np.abs(b - 236) < 10)
a[..., 3] = np.where(trouser, a[..., 3] * ramp, a[..., 3])            # the trouser fades in; the shoe stays solid
Image.fromarray(a.astype(np.uint8), 'RGBA').save(os.path.join(PARTS, 'kick_leg.png'))

# ---- the smear (built premultiplied, saved with straight alpha)
N = 440; C = N / 2; S2 = 2; n = N * S2
y, x = np.mgrid[0:n, 0:n].astype(np.float32)
dx = (x + 0.5) / S2 - C; dy = (y + 0.5) / S2 - C
rad = np.hypot(dx, dy); th = np.degrees(np.arctan2(dx, dy))
ang = sstep(-40, -16, th) * (1 - sstep(134, 156, th))                 # the swing: from a little behind him to up in front
front = 0.62 + 0.38 * sstep(-30, 120, th)                              # denser toward the end of the kick
def band(r0, r1, f=7.0): return sstep(r0 - f, r0 + f, rad) * (1 - sstep(r1 - f, r1 + f, rad))
lines = 0.74 + 0.26 * np.cos(rad * 0.42 + np.sin(np.radians(th) * 3.0) * 1.3) ** 2     # arcs of speed lines
haze = band(40, 196, 26) * sstep(-62, -20, th) * (1 - sstep(128, 172, th)) * 0.34
layers = [((255, 222, 80), haze, False),
          ((225, 229, 240), band(70, 98, 12) * 0.26, True), ((255, 107, 87), band(96, 150, 8) * 0.80, True),
          ((255, 188, 179), band(108, 122, 5) * 0.36, True), ((255, 255, 255), band(148, 172, 6) * 0.88, True)]
P = np.zeros((n, n, 3), np.float32); A = np.zeros((n, n), np.float32)
for col, al, shaped in layers:
    if shaped: al = al * ang * front * lines
    for c in range(3): P[..., c] = P[..., c] * (1 - al) + col[c] * al
    A = A * (1 - al) + al
P = P.reshape(N, S2, N, S2, 3).mean(axis=(1, 3)); A = A.reshape(N, S2, N, S2).mean(axis=(1, 3))
rgb = np.where(A[..., None] > 1e-4, P / np.maximum(A[..., None], 1e-4), 255.0)
Image.fromarray(np.dstack([rgb, A * 255]).clip(0, 255).astype(np.uint8), 'RGBA').save(os.path.join(PARTS, 'kick_smear.png'))

# ---- the bolt
BW, BH, K = 150, 60, 4
YEL = (255, 205, 30)
pts = [(px * K, py * K) for px, py in [(8, 36), (42, 18), (60, 40), (94, 14), (106, 36), (142, 22)]]
glow = Image.new('L', (BW * K, BH * K), 0); ImageDraw.Draw(glow).line(pts, fill=170, width=20 * K, joint='curve')
glow = glow.filter(ImageFilter.GaussianBlur(5 * K))
solid = Image.new('L', (BW * K, BH * K), 0); sd = ImageDraw.Draw(solid); sd.line(pts, fill=255, width=12 * K, joint='curve')
for q in pts: sd.ellipse([q[0] - 6 * K, q[1] - 6 * K, q[0] + 6 * K, q[1] + 6 * K], fill=255)
core = Image.new('L', (BW * K, BH * K), 0); ImageDraw.Draw(core).line(pts, fill=255, width=5 * K, joint='curve')
ga, sa, ca = [np.array(im.resize((BW, BH), Image.LANCZOS)).astype(np.float32) / 255 for im in (glow, solid, core)]
colr = np.zeros((BH, BW, 3), np.float32)
for c in range(3): colr[..., c] = YEL[c] * (1 - ca) + (255, 251, 220)[c] * ca
Image.fromarray(np.dstack([colr, np.maximum(ga, sa) * 255]).clip(0, 255).astype(np.uint8), 'RGBA').save(os.path.join(PARTS, 'kick_bolt.png'))
print('wrote kick_leg, kick_smear and kick_bolt to', PARTS)
