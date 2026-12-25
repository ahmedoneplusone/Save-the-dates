"""Exports رؤيا's dress-up layers as the game's parts (Resources/Art/shop/parts/roya_*.png, 768 x 1280, 4 px a unit,
feet pivot 76 px up), matching حمودي's: body (both feet, the hand on her hip), armless body (for the weapon rig), the
thumbs-up arm, the hem-holding arm, each hair's back and front, each head piece's back and front, her faces and kick legs.
Usage: python roya_export.py <out folder> <folder with his kick_leg.png, face_focus.png, face_focus2.png>"""
import json, os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw
import roya_parts as R
from concepts import svg, body, head, inner, SKIN
from concepts3 import face_girl

OUT, SRC = sys.argv[1], sys.argv[2]
PARTS = os.path.join(OUT, 'shop', 'parts')
os.makedirs(PARTS, exist_ok=True)
entries = []

def entry(name, layer, note, w=768, h=1280, pivot=(384, 76)):
    entries.append({'name': 'shop/parts/' + name, 'file': 'shop/parts/%s.png' % name, 'category': 'shop', 'width': w, 'height': h,
                    'pxPerUnit': 4, 'pivot': {'x': pivot[0], 'y': pivot[1]}, 'boardRect': [139, 245, 192, 320] if w == 768 else None,
                    'notes': note, 'layerOrder': layer, 'svg': 'shop/parts/%s.svg' % name})
    if w != 768: del entries[-1]['boardRect']

def write(name, inner_svg, layer, note):
    s = svg(inner_svg)
    p = os.path.join(PARTS, name)
    open(p + '.svg', 'w').write(s)
    subprocess.run(['rsvg-convert', '-w', '768', '-h', '1280', p + '.svg', '-o', p + '.png'], check=True)
    entry(name, layer, note)

KEY = {'dress_pink': 'pink', 'dress_purple': 'purple', 'dress_teal': 'teal', 'dress_yellow': 'yellow', 'dress_sadu': 'sadu', 'dress_green': 'green'}
NOTE = "رؤيا (update 1.7), drawn on حمودي's dress-up canvas (Tools/roya)."

def hem_arm(c, cuff):
    # holding her hem up to catch dates, like his arm_hem: a straight sleeve with the hand at its foot
    return ('<path d="M15.9 -94 L 15.9 -56" stroke="%s" stroke-width="10.6" stroke-linecap="round"/>' % c
            + '<path d="M11.4 -57.6 L 20.4 -57.6" stroke="%s" stroke-width="3" stroke-linecap="round"/>' % cuff
            + '<circle cx="15.9" cy="-52.6" r="5.4" fill="%s"/>' % SKIN)

for did, name, price, fn in R.DRESSES:
    k = KEY[did]
    t, c, sh, cuff, _ = fn()
    ba, fa = R.arms(c, cuff=cuff)
    legs = R.legs_shoes(sh, '#FFFFFF')
    write('roya_body_' + k, inner('shadow')[:0] + body(legs + t + ba), 1, NOTE + ' Body with the hand on her hip, both feet down.')
    write('roya_body_%s_armless' % k, body(legs + t), 1, NOTE + ' Body without arms, for the weapon rig.')
    write('roya_arm_front_' + k, body(fa), 11, NOTE + ' The thumbs-up arm.')
    write('roya_arm_hem_' + k, body(hem_arm(c, cuff)), 11, NOTE + ' The arm holding her hem up to catch dates.')

for hid, name, price, fn in R.HAIRS:
    b, f = fn()
    k = hid.replace('hair_', '')
    write('roya_hair_%s_back' % k, b, 3, NOTE + ' Hair behind her head and body.')
    write('roya_hair_%s_front' % k, f, 5, NOTE + ' Hair over her forehead, braids and locks.')

for xid, name, price, fn in R.HEADS:
    b, f, shows = fn(None)
    k = xid.replace('head_', '')
    if b: write('roya_head_%s_back' % k, b, 3, NOTE + ' The back of the head piece, behind her body.')
    if f: write('roya_head_%s_front' % k, f, 8, NOTE + ' The head piece over her hair.')

write('roya_face_default', face_girl(), 5, NOTE + ' Her face: his eyes and grin, thin arched brows, a lid line with a lash flick.')

# ---- her focused faces, from his (Tools/kid/focus_face.py): his thick brows go, thin ones go in, a lash flick on each eye
def girl_focus(src, dst, shut_left=False):
    a = np.array(Image.open(src).convert('RGBA'))
    for x0, y0, x1, y1 in ((190, 300, 590, 414),):
        sub = a[y0:y1, x0:x1]
        dark = (sub[..., :3].astype(int).sum(-1) < 200) & (sub[..., 3] > 0)
        sub[dark] = 0
    im = Image.fromarray(a, 'RGBA')
    SS = 4
    L = Image.new('RGBA', (768 * SS, 1280 * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(L)
    col = (58, 42, 42, 255)
    def line(pts, w): d.line([v * SS for v in pts], fill=col, width=w * SS, joint='curve')
    # brows: thin, angled down toward the nose (concentrating), as his but finer
    line((244, 428, 282, 416, 330, 426), 9)
    line((440, 422, 488, 408, 526, 418), 9)
    # lash flicks at the outer corners of the lids
    line((236, 456, 220, 444), 8)
    if not shut_left:
        pass
    line((536, 452, 552, 440), 8)
    L = L.resize((768, 1280), Image.LANCZOS)
    im.alpha_composite(L)
    im.save(dst)

for n in ('face_focus', 'face_focus2'):
    girl_focus(os.path.join(SRC, n + '.png'), os.path.join(PARTS, 'roya_' + n + '.png'))
    entry('roya_' + n, 5, NOTE + ' Her concentrating face, made from his %s.png: finer brows and lash flicks.' % n)
    del entries[-1]['svg']

# ---- her kick legs: his, with her trousers (the dress's shade) and white shoes
def recolour(src, dst, trouser):
    a = np.array(Image.open(src).convert('RGBA')).astype(int)
    rgb = a[..., :3]; al = a[..., 3] > 0
    tr = np.array([int(trouser[i:i + 2], 16) for i in (1, 3, 5)])
    grey = (np.abs(rgb - np.array([225, 229, 240])).sum(-1) < 70) & (rgb.min(-1) > 180) & ~((rgb >= 250).all(-1))
    shade = rgb.mean(-1, keepdims=True) / 230.0
    a[..., :3] = np.where((grey & al)[..., None], np.clip(tr * shade, 0, 255), rgb)
    red = (rgb[..., 0] > 230) & (rgb[..., 1] < 140) & al
    a[red, 0:3] = [250, 250, 252]
    pinkish = (rgb[..., 0] > 240) & (rgb[..., 1] > 160) & (rgb[..., 1] < 200) & al
    a[pinkish, 0:3] = [236, 236, 242]
    sole = (rgb >= 250).all(-1) & al & ~red
    a[sole, 0:3] = [255, 143, 184]
    Image.fromarray(a.astype(np.uint8), 'RGBA').save(dst)

for did, name, price, fn in R.DRESSES:
    k = KEY[did]
    _, c, sh, _, _ = fn()
    recolour(os.path.join(SRC, 'kick_leg.png'), os.path.join(PARTS, 'roya_kick_leg_%s.png' % k), sh)
    entry('roya_kick_leg_' + k, 0, NOTE + ' Her kicking leg (from the knee down), his with her trousers and white shoes.', 200, 176, (76, 150))
    del entries[-1]['svg']

json.dump(entries, open(os.path.join(OUT, 'manifest_roya.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(entries), 'parts')

# ---- her loader close-up (KidBust): seven eating faces made from her face like his (Tools/kid/faces.py), and her
# sleeves in each جلابية's colour (his white ones recoloured)
LOADER = os.path.join(OUT, 'loader'); os.makedirs(LOADER, exist_ok=True)
env = dict(os.environ, ROYA_FACE=os.path.join(PARTS, 'roya_face_default.png'), ROYA_OUT=LOADER)
subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'roya_faces.py')], env=env, check=True)
for f in ('smirk', 'look', 'eager', 'aah', 'chew1', 'chew2', 'yum'):
    entries.append({'name': 'loader/roya_face_' + f, 'file': 'loader/roya_face_%s.png' % f, 'category': 'loader', 'width': 395, 'height': 329,
                    'pxPerUnit': 4, 'pivot': {'x': 198, 'y': 165}, 'notes': NOTE + ' Her eating face in the loader (Tools/roya/roya_faces.py).'})

def sleeve(src, dst, colour):
    a = np.array(Image.open(src).convert('RGBA')).astype(float)
    c = np.array([int(colour[i:i + 2], 16) for i in (1, 3, 5)], float)
    cloth = (a[..., :3].min(-1) > 200) & (a[..., 3] > 0)
    k = a[..., :3].mean(-1, keepdims=True) / 250.0
    a[..., :3] = np.where(cloth[..., None], np.clip(c * k, 0, 255), a[..., :3])
    Image.fromarray(a.astype(np.uint8), 'RGBA').save(dst)

for did, name, price, fn in R.DRESSES:
    k = KEY[did]
    _, c, sh, _, _ = fn()
    for part, (w, h, px, py) in (('arm_upper', (101, 331, 50, 281)), ('arm_fore', (106, 293, 53, 242))):
        sleeve(os.path.join(SRC, part + '_white.png'), os.path.join(LOADER, 'roya_%s_%s.png' % (part, k)), c)
        entries.append({'name': 'loader/roya_%s_%s' % (part, k), 'file': 'loader/roya_%s_%s.png' % (part, k), 'category': 'loader', 'width': w, 'height': h,
                        'pxPerUnit': 4, 'pivot': {'x': px, 'y': py}, 'notes': NOTE + ' Her sleeve in the loader, in this جلابية\'s colour.'})

# ---- shop pictures: each piece on her (a جلابية on its own, a haircut or head piece on her head), and her ready looks
SHOP = os.path.join(OUT, 'shop'); os.makedirs(SHOP, exist_ok=True)

def render(svg_text, path, box):
    tmp = path + '.svg'
    open(tmp, 'w').write(svg_text)
    subprocess.run(['rsvg-convert', '-w', '768', '-h', '1280', tmp, '-o', path], check=True)
    os.remove(tmp)
    im = Image.open(path).convert('RGBA').crop(box)
    im.save(path)
    return im.size

def shop_entry(name, size, note):
    entries.append({'name': 'shop/' + name, 'file': 'shop/%s.png' % name, 'category': 'shop', 'width': size[0], 'height': size[1],
                    'pxPerUnit': 4, 'pivot': {'x': size[0] / 2, 'y': size[1] / 2}, 'notes': NOTE + ' ' + note})

for did, name, price, fn in R.DRESSES:
    t, c, sh, cuff, _ = fn()
    ba, fa = R.arms(c, cuff=cuff)
    size = render(svg(body(R.legs_shoes(sh, '#FFFFFF') + t + ba + fa)), os.path.join(SHOP, 'icon_' + did.replace('dress_', 'rdress_') + '.png'), (136, 576, 692, 1224))
    shop_entry('icon_' + did.replace('dress_', 'rdress_'), size, 'Shop tile: the جلابية.')
# (haircuts, head pieces and ready looks need no pictures: the shop stacks the layers themselves, KidHead and KidPortrait)

json.dump(entries, open(os.path.join(OUT, 'manifest_roya.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(entries), 'parts')

# ---- her loader close-up (KidBust): seven eating faces made from her face like his (Tools/kid/faces.py), and her
# sleeves in each جلابية's colour (his white ones recoloured)
LOADER = os.path.join(OUT, 'loader'); os.makedirs(LOADER, exist_ok=True)
env = dict(os.environ, ROYA_FACE=os.path.join(PARTS, 'roya_face_default.png'), ROYA_OUT=LOADER)
subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'roya_faces.py')], env=env, check=True)
for f in ('smirk', 'look', 'eager', 'aah', 'chew1', 'chew2', 'yum'):
    entries.append({'name': 'loader/roya_face_' + f, 'file': 'loader/roya_face_%s.png' % f, 'category': 'loader', 'width': 395, 'height': 329,
                    'pxPerUnit': 4, 'pivot': {'x': 198, 'y': 165}, 'notes': NOTE + ' Her eating face in the loader (Tools/roya/roya_faces.py).'})

def sleeve(src, dst, colour):
    a = np.array(Image.open(src).convert('RGBA')).astype(float)
    c = np.array([int(colour[i:i + 2], 16) for i in (1, 3, 5)], float)
    cloth = (a[..., :3].min(-1) > 200) & (a[..., 3] > 0)
    k = a[..., :3].mean(-1, keepdims=True) / 250.0
    a[..., :3] = np.where(cloth[..., None], np.clip(c * k, 0, 255), a[..., :3])
    Image.fromarray(a.astype(np.uint8), 'RGBA').save(dst)

for did, name, price, fn in R.DRESSES:
    k = KEY[did]
    _, c, sh, _, _ = fn()
    for part, (w, h, px, py) in (('arm_upper', (101, 331, 50, 281)), ('arm_fore', (106, 293, 53, 242))):
        sleeve(os.path.join(SRC, part + '_white.png'), os.path.join(LOADER, 'roya_%s_%s.png' % (part, k)), c)
        entries.append({'name': 'loader/roya_%s_%s' % (part, k), 'file': 'loader/roya_%s_%s.png' % (part, k), 'category': 'loader', 'width': w, 'height': h,
                        'pxPerUnit': 4, 'pivot': {'x': px, 'y': py}, 'notes': NOTE + ' Her sleeve in the loader, in this جلابية\'s colour.'})

# ---- shop pictures: each piece on her (a جلابية on its own, a haircut or head piece on her head), and her ready looks
SHOP = os.path.join(OUT, 'shop'); os.makedirs(SHOP, exist_ok=True)

def render(svg_text, path, box):
    tmp = path + '.svg'
    open(tmp, 'w').write(svg_text)
    subprocess.run(['rsvg-convert', '-w', '768', '-h', '1280', tmp, '-o', path], check=True)
    os.remove(tmp)
    im = Image.open(path).convert('RGBA').crop(box)
    im.save(path)
    return im.size

def shop_entry(name, size, note):
    entries.append({'name': 'shop/' + name, 'file': 'shop/%s.png' % name, 'category': 'shop', 'width': size[0], 'height': size[1],
                    'pxPerUnit': 4, 'pivot': {'x': size[0] / 2, 'y': size[1] / 2}, 'notes': NOTE + ' ' + note})

for did, name, price, fn in R.DRESSES:
    t, c, sh, cuff, _ = fn()
    ba, fa = R.arms(c, cuff=cuff)
    size = render(svg(body(R.legs_shoes(sh, '#FFFFFF') + t + ba + fa)), os.path.join(SHOP, 'icon_' + did.replace('dress_', 'rdress_') + '.png'), (136, 576, 692, 1224))
    shop_entry('icon_' + did.replace('dress_', 'rdress_'), size, 'Shop tile: the جلابية.')
for hid, name, price, fn in R.HAIRS:
    size = render(R.compose(hair=hid, headp='head_none'), os.path.join(SHOP, 'icon_r' + hid + '.png'), HEADBOX if hid not in ('hair_braids', 'hair_long', 'hair_side_braid', 'hair_ponytail') else (110, 120, 658, 900))
    shop_entry('icon_r' + hid, size, 'Shop tile: the haircut on her.')
for xid, name, price, fn in R.HEADS:
    size = render(R.compose(headp=xid), os.path.join(SHOP, 'icon_r' + xid + '.png'), (110, 90, 658, 900))
    shop_entry('icon_r' + xid, size, 'Shop tile: the head piece on her.')
for oid, name, d, h, g, hr in R.OUTFITS:
    size = render(R.compose(d, hr, h, g), os.path.join(SHOP, 'look_r_' + oid + '.png'), (60, 60, 708, 1240))
    shop_entry('look_r_' + oid, size, 'Shop tile: her ready look «%s».' % name)

json.dump(entries, open(os.path.join(OUT, 'manifest_roya.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(entries), 'entries in all')
