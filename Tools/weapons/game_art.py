"""Sprites for play and the shop, made from the design drawings (designs.py): forks without bands, bows without strings,
pouches, quivers, rocks and arrows for every حصى style, trail particles, the special shots, and icons. Writes PNGs under
out/<Resources/Art path> and returns manifest entries. Sizes are in board units; textures are 6 px a board unit."""
import json, math, os, re, subprocess, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import designs as D
W = os.path.dirname(os.path.abspath(__file__)) + '/'
OUT = W + 'out/'
PPU = 6.0          # texture pixels per board unit
ENTRIES = []

def render_svg(svg_text, rel, w_px, h_px):
    p = OUT + rel
    os.makedirs(os.path.dirname(p), exist_ok=True)
    s = re.sub(r'width="[^"]*" height="[^"]*"', f'width="{w_px}" height="{h_px}"', svg_text, count=1)
    open(p[:-4] + '.svg', 'w').write(s)
    subprocess.run(['rsvg-convert', '-o', p, p[:-4] + '.svg'], check=True)
    os.remove(p[:-4] + '.svg')
    return p

def entry(rel, w, h, px, py_from_bottom, cat, notes, ppu=PPU):
    ENTRIES.append({'name': rel[:-4], 'file': rel, 'category': cat, 'width': w, 'height': h, 'pxPerUnit': ppu,
                    'pivot': {'x': round(px, 2), 'y': round(py_from_bottom, 2)}, 'notes': notes})

def body_of(svg_text):
    m = re.search(r'<defs>(.*?)</defs>(.*)</svg>', svg_text, re.S)
    return m.group(1), m.group(2)

def sprite(svg_text, vb, rel, units_per_svg, pivot_svg, cat, notes):
    """Render the SVG's viewBox vb at units_per_svg board units per SVG unit; pivot given in SVG coordinates."""
    x, y, w, h = vb
    defs, body = body_of(svg_text)
    s = f'<svg xmlns="http://www.w3.org/2000/svg" width="1" height="1" viewBox="{x} {y} {w} {h}"><defs>{defs}</defs>{body}</svg>'
    w_px = int(round(w * units_per_svg * PPU)); h_px = int(round(h * units_per_svg * PPU))
    render_svg(s, rel, w_px, h_px)
    px = (pivot_svg[0] - x) / w * w_px
    py = (y + h - pivot_svg[1]) / h * h_px        # from the bottom
    entry(rel, w_px, h_px, px, py, cat, notes)
    return w_px, h_px

def strip_bands(svg_text):
    return re.sub(r'<path d="M-15 -24 L -6.5 47".*?</g>', '', svg_text, flags=re.S)

# ---------------------------------------------------------------- the نبّاطات in play: the fork alone, pivot at the grip
FORK_U = 28.0 / 70.0                       # 70 SVG units (prong tip to handle end) = 28 board units
GRIP = (0, 22)
def forks():
    data = {}
    for n, name, price, f in D.SLINGS:
        s = strip_bands(f())
        sprite(s, (-32, -36, 64, 80), f'weapons/fork_{n}.png', FORK_U, GRIP, 'gear',
               f'{name}: the fork held in play, without its bands (drawn by the game); pivot at the grip')
        data[n] = {'tips': [[(-15 - GRIP[0]) * FORK_U, (GRIP[1] + 24) * FORK_U], [(15 - GRIP[0]) * FORK_U, (GRIP[1] + 24) * FORK_U]]}
    return data

# ---------------------------------------------------------------- the bows in play: limbs alone (string drawn by the game)
BOW_U = 40.0 / 104.0
def strip_bow(svg_text):
    s = re.sub(r'<path d="M[0-9.]+ -[0-9.]+ L [0-9.]+ [0-9.]+" stroke="#[0-9A-Fa-f]+" stroke-width="1\.[23]"/>', '', svg_text)   # the string
    i = s.find('<path d="M13.5 0') if '<path d="M13.5 0' in s else -1
    return s

def bows():
    data = {}
    tips = {'bow_bedouin': (9, 52), 'bow_crescent': (10, 50), 'bow_falcon': (12.5, 49), 'bow_warrior': (7, 42)}
    for n, name, price, f in D.BOWS:
        s = f()
        s = re.sub(r'<path d="M[0-9.]+ -?[0-9.]+ L [0-9.]+ -?[0-9.]+" stroke="#[0-9A-Fa-f]+" stroke-width="1\.[23]"/>', '', s, count=1)
        s = re.sub(r'<path d="M[0-9.]+ 0 L -[0-9.]+ 0".*$', '</svg>', s, flags=re.S)       # the arrow (drawn last)
        if not s.endswith('</svg>'): s += '</svg>'
        tx, ty = tips[n]
        sprite(s, (-34, -60, 60, 120), f'weapons/limbs_{n[4:]}.png', BOW_U, (0, 0), 'gear',
               f'{name}: the bow held in play, without its string (drawn by the game); pivot at the grip, the target to the left')
        data[n] = {'tips': [[tx * BOW_U, ty * BOW_U], [tx * BOW_U, -ty * BOW_U]]}
    return data

# ---------------------------------------------------------------- pouches and quivers, icons
def worn():
    for k, f in D.POUCHES.items():
        sprite(f(), D.PVB, f'weapons/pouch_{k[3:]}.png', 17.0 / 62.0, (0, -30), 'gear', 'the مخباة at his hip; pivot where it hangs from the belt')
    for k, f in D.QUIVERS.items():
        sprite(f(), D.QVB, f'weapons/quiver_{k[4:]}.png', 40.0 / 110.0, (0, 0), 'gear', 'the جعبة on his back; pivot at its middle')

def icons():
    for n, name, price, f in D.SLINGS:
        sprite(f(), (-34, -40, 68, 100), f'weapons/{n}.png', 0.62, (0, 10), 'gear', f'{name}: shop and level-card picture')
    for n, name, price, f in D.BOWS:
        sprite(f(), (-34, -60, 60, 120), f'weapons/{n}.png', 0.52, (0, 0), 'gear', f'{name}: shop and level-card picture')
    for n, name, price, f in D.ROCKS:
        sprite(f(), D.rvb(), f'ammo/strip_{n[3:]}.png', 0.5, (-60, 0), 'gear', f'{name}: the حصاة and its trail, for the shop')

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    meta = {'forks': forks(), 'bows': bows()}
    worn(); icons()
    json.dump(meta, open(W + 'weapon_meta.json', 'w'), indent=1)
    json.dump(ENTRIES, open(W + 'entries_a.json', 'w'), ensure_ascii=False, indent=1)
    print(len(ENTRIES), 'sprites'); print(json.dumps(meta)[:600])

# ---------------------------------------------------------------- the حصى in flight (one per style), 32 SVG units across
ROCK_VB = (-16, -16, 32, 32)
def rock_bodies():
    R = D.rock
    pearl = ('<defs><radialGradient id="pg9" cx="0.38" cy="0.35" r="0.75"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.6" stop-color="#EEE6F6"/>'
             '<stop offset="1" stop-color="#C2B3D8"/></radialGradient></defs><circle r="9.5" fill="url(#pg9)"/><circle cx="-3.4" cy="-3.6" r="2.6" fill="#fff"/>')
    water = ('<defs><radialGradient id="wd9" cx="0.35" cy="0.35" r="0.75"><stop offset="0" stop-color="#D8F2FF"/><stop offset="0.55" stop-color="#3FA9F5"/>'
             '<stop offset="1" stop-color="#1C6FD1"/></radialGradient></defs><circle r="9.5" fill="url(#wd9)"/><ellipse cx="-3.4" cy="-3.6" rx="2.6" ry="1.8" fill="#fff" opacity="0.9"/>'
             '<path d="M-6 4 Q 0 8 6 4" stroke="#BFE8FF" stroke-width="1.2" fill="none"/>')
    ice = ('<defs><linearGradient id="ic9" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.5" stop-color="#BDEBFF"/><stop offset="1" stop-color="#6CC7F0"/></linearGradient></defs>'
           '<path d="M0 -11 L 9 -3 L 6 9 L -6 9 L -9 -3 Z" fill="#4FA8D8"/><path d="M0 -11 L 9 -3 L 6 9 L -6 9 L -9 -3 Z" transform="scale(0.85)" fill="url(#ic9)"/>'
           '<path d="M0 -9 L 0 7 M-7 -2 L 7 -2" stroke="#FFFFFF" stroke-width="0.8" opacity="0.8"/>')
    glow = lambda c: f'<defs><filter id="g9" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="2"/></filter></defs><circle r="12.5" fill="{c}" filter="url(#g9)" opacity="0.55"/>'
    specks = ''.join(f'<circle cx="{x}" cy="{y}" r="0.9" fill="#FFFFFF"/>' for x, y in ((-3, -2), (2, 1), (-1, 3), (3, -3)))
    spr = ''.join(f'<rect x="{x}" y="{y}" width="3" height="1.2" rx="0.6" fill="{c}" transform="rotate({r} {x} {y})"/>' for x, y, r, c in ((-4, -4, 30, '#E8384F'), (2, -5, -20, '#3FA9F5'), (-1, 2, 60, '#FFD447'), (4, 1, 10, '#3DBE6C'), (-5, 1, -40, '#B04CD8')))
    return {
        'rk_plain': R('#B09E84', '#DCD0BC', '#F6F0E6'),
        'rk_sand': R('#C98F45', '#E6B36A', '#FFF0C8', extra='<path d="M-7 -2 Q 0 0 7 -3 M-6 3 Q 0 5 6 2" stroke="#B87E3A" stroke-width="1.2" fill="none"/>'),
        'rk_mint': R('#4F7A3E', '#79A85E', '#DDF5C8'),
        'rk_rose': R('#E58AA5', '#F7C1D1', '#FFFFFF'),
        'rk_pearl': pearl, 'rk_water': water, 'rk_ice': ice,
        'rk_oud': R('#3B2418', '#5C3A26', '#C9A07A', extra='<path d="M-6 -3 Q 0 -1 6 -4 M-7 1 Q 0 3 7 0 M-5 4 Q 0 6 5 4" stroke="#24150D" stroke-width="0.9" fill="none"/><circle cx="7" cy="-1" r="1.6" fill="#FF8A3D"/>'),
        'rk_suhail': R('#1F2A5C', '#33458A', '#AFC2FF', extra=specks),
        'rk_rainbow': R('#F4F0F7', '#FFFFFF', '#FFFFFF', extra=spr),
        'rk_lightning': glow('#22E1FF') + R('#2B3245', '#46506A', '#9EF3FF', extra='<path d="M-8 1 L -5 -1 L -3 1 L 0 -2 L 2 0 L 5 -2 M-2 5 L 0 3 L 3 5" stroke="#7FF3FF" stroke-width="1.4" fill="none" stroke-linejoin="round" stroke-linecap="round"/>'),
        'rk_meteor': glow('#FF7A1A') + R('#3A2A2A', '#5A4040', '#FF9A5A', extra='<path d="M-8 1 L -5 -1 L -3 1 L 0 -2 L 2 0 L 5 -2 M-2 5 L 0 3 L 3 5" stroke="#FF7A1A" stroke-width="1.4" fill="none" stroke-linecap="round" stroke-linejoin="round"/>'),
    }

def svgwrap(inner, vb):
    x, y, w, h = vb
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="1" height="1" viewBox="{x} {y} {w} {h}"><defs></defs>{inner}</svg>'

ROCK_U = 23.6 / 32      # the rock body (19 SVG units) comes out 14 board units across before BallsView.Size
def rocks():
    for k, inner in rock_bodies().items():
        sprite(svgwrap(inner, ROCK_VB), ROCK_VB, f'ammo/rock_{k[3:]}.png', ROCK_U, (0, 0), 'gear', 'a حصاة in flight (32 units across before Size: the stone itself is 19)')

# ---------------------------------------------------------------- arrows in flight: pointing right, 30 board units long
ARROW_VB = (-21, -7, 42, 14)
ARROW_U = 30.0 / 40.0
def arrow_svg(head, fl, shaft='#C9A66B', glow=None, extra=''):
    h0, h1 = head; f0, f1 = fl
    g = ''
    if glow: g = f'<defs><filter id="ga" x="-60%" y="-200%" width="220%" height="500%"><feGaussianBlur stdDeviation="1.6"/></filter></defs><path d="M10 0 L 20 0" stroke="{glow}" stroke-width="7" filter="url(#ga)" opacity="0.8"/>'
    return (g + f'<path d="M-17 0 L 13 0" stroke="#7A5A30" stroke-width="2.8" stroke-linecap="round"/><path d="M-17 -0.5 L 13 -0.5" stroke="{shaft}" stroke-width="1.4"/>'
            f'<path d="M20 0 L 12 -4.4 L 14 0 L 12 4.4 Z" fill="{h0}"/><path d="M19 -0.2 L 13.2 -3 L 14.4 -0.2 Z" fill="{h1}"/>'
            f'<path d="M-16 0 L -9 -5.6 L -4 -5.6 L -10 0 Z" fill="{f0}"/><path d="M-16 0 L -9 5.6 L -4 5.6 L -10 0 Z" fill="{f0}"/>'
            f'<path d="M-13 0 L -8 -3.4 L -6 -3.4 L -10 0 Z" fill="{f1}" opacity="0.85"/><circle cx="-18" cy="0" r="1.6" fill="#3A2A1A"/>' + extra)

ARROWS = {
    'rk_plain': (('#5C6670', '#B8C2CC'), ('#E8384F', '#FFFFFF')),
    'rk_sand': (('#8A5A1E', '#E6B36A'), ('#C98F45', '#FFF0C8')),
    'rk_mint': (('#1F6E3A', '#7ED68F'), ('#3DBE6C', '#DDF5C8')),
    'rk_rose': (('#B04A6A', '#F7C1D1'), ('#F06A8F', '#FFFFFF')),
    'rk_pearl': (('#9C8AB4', '#FFFFFF'), ('#F3E8FA', '#F3C6E0')),
    'rk_water': (('#1C6FD1', '#BFE8FF'), ('#3FA9F5', '#E6F7FF')),
    'rk_ice': (('#4FA8D8', '#FFFFFF'), ('#BDEBFF', '#FFFFFF')),
    'rk_oud': (('#3B2418', '#C9A07A'), ('#7E6E96', '#B9AECB')),
    'rk_suhail': (('#1F2A5C', '#AFC2FF'), ('#FFD447', '#FFFFFF')),
    'rk_rainbow': (('#5B5BD6', '#FFFFFF'), ('#E8384F', '#FFD447')),
    'rk_lightning': (('#0E7C91', '#7FF3FF'), ('#22E1FF', '#FFFFFF')),
    'rk_meteor': (('#B8331C', '#FFB347'), ('#FF7A1A', '#FFE27A')),
}
GLOW = {'rk_lightning': '#22E1FF', 'rk_meteor': '#FF7A1A'}
def arrows():
    for k, (head, fl) in ARROWS.items():
        extra = ''
        if k == 'rk_rainbow':
            extra = ''.join(f'<path d="M{-15 + i * 1.4} 0 L {-8 + i * 1.4} {-5.6 + i * 0.8} " stroke="{c}" stroke-width="1"/>' for i, c in enumerate(['#E8384F', '#FF8A3D', '#FFD447', '#3DBE6C', '#3FA9F5', '#B04CD8']))
        sprite(svgwrap(arrow_svg(head, fl, glow=GLOW.get(k), extra=extra), ARROW_VB), ARROW_VB, f'ammo/arrow_{k[3:]}.png', ARROW_U, (0, 0), 'gear', 'an arrow in flight, pointing right; pivot at its middle')

# ---------------------------------------------------------------- the special shots for the نبّاطة and the bows
def specials():
    R = D.rock
    glow = lambda c, r=12.5: f'<defs><filter id="gs" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="2"/></filter></defs><circle r="{r}" fill="{c}" filter="url(#gs)" opacity="0.6"/>'
    twin = ('<g transform="translate(-4 -2)">' + R('#9A8A72', '#CFC3AE', '#F6F0E6', r=7, seed=3) + '</g><g transform="translate(5 3)">' + R('#B09E84', '#DCD0BC', '#F6F0E6', r=7, seed=5) + '</g>'
            '<path d="M-1 -9 L 1 -3 L -1 1 L 1 6 L -1 10" stroke="#FFE27A" stroke-width="1.6" fill="none" stroke-linejoin="round"/>')
    ember = glow('#FF6A1A') + R('#2A1A16', '#4A2C24', '#FF9A5A', extra='<path d="M-8 1 L -5 -1 L -3 1 L 0 -2 L 2 0 L 5 -2 M-2 5 L 0 3 L 3 5 M1 -6 L 2 -4" stroke="#FFB347" stroke-width="1.6" fill="none" stroke-linecap="round" stroke-linejoin="round"/>')
    rocket = ('<path d="M-9 0 C -15 -5 -22 -3 -26 0 C -22 3 -15 5 -9 0 Z" fill="#FF7A1A"/><path d="M-9 0 C -13 -2.6 -17 -1.6 -20 0 C -17 1.6 -13 2.6 -9 0 Z" fill="#FFE27A"/>'
              '<rect x="-12" y="-4.2" width="7" height="8.4" rx="1.6" fill="#8E9AAE"/><rect x="-12" y="-4.2" width="7" height="2.4" fill="#C9D2DC"/>' + R('#B09E84', '#DCD0BC', '#F6F0E6'))
    out = {'twin_rock': (twin, ROCK_VB, ROCK_U), 'ember_rock': (ember, ROCK_VB, ROCK_U), 'rocket_rock': (rocket, (-28, -16, 44, 32), ROCK_U)}
    twin_a = arrow_svg(('#5C6670', '#B8C2CC'), ('#FFD447', '#FFFFFF'), extra='<path d="M14 0 L 20 -5 L 17 -6.5 Z M14 0 L 20 5 L 17 6.5 Z" fill="#5C6670"/>')
    ember_a = arrow_svg(('#B8331C', '#FFB347'), ('#FF7A1A', '#FFE27A'), glow='#FF6A1A',
                        extra='<path d="M14 0 C 11 -6 6 -5 3 -7 C 6 -3 6 -1 4 0 C 6 1 6 3 3 7 C 6 5 11 6 14 0 Z" fill="#FF8A2E" opacity="0.95"/><path d="M13 0 C 11 -3 8 -3 6 -3.4 C 8 -1.4 8 1.4 6 3.4 C 8 3 11 3 13 0 Z" fill="#FFE27A"/>')
    rocket_a = arrow_svg(('#5C6670', '#B8C2CC'), ('#E8384F', '#FFFFFF'),
                         extra='<rect x="-6" y="-3.4" width="9" height="6.8" rx="1.6" fill="#8E9AAE"/><rect x="-6" y="-3.4" width="9" height="2" fill="#C9D2DC"/>'
                               '<path d="M-6 0 C -10 -3 -15 -2 -18 0 C -15 2 -10 3 -6 0 Z" fill="#FF7A1A" opacity="0.95"/>')
    for k, inner in (('twin_arrow', twin_a), ('ember_arrow', ember_a), ('rocket_arrow', rocket_a)):
        out[k] = (inner, ARROW_VB, ARROW_U)
    for k, (inner, vb, u) in out.items():
        sprite(svgwrap(inner, vb), vb, f'gear/{k}.png', u, (0, 0), 'gear', 'a special shot for the نبّاطة or a bow (in flight and as its icon)')

# ---------------------------------------------------------------- trail particles (white ones are tinted by the game)
PART_VB = (-8, -8, 16, 16)
def particles():
    P = {
        'puff': '<defs><radialGradient id="pf"><stop offset="0" stop-color="#FFFFFF" stop-opacity="1"/><stop offset="0.6" stop-color="#FFFFFF" stop-opacity="0.6"/><stop offset="1" stop-color="#FFFFFF" stop-opacity="0"/></radialGradient></defs><circle r="7.6" fill="url(#pf)"/>',
        'dot': '<circle r="3.4" fill="#FFFFFF"/>',
        'flame': '<path d="M7 0 C 2 -5 -4 -5 -7 -1 C -3 -1 -2 1 -6 3 C -1 4 3 4 7 0 Z" fill="#FF6A2A"/><path d="M6 0 C 2 -3 -2 -3 -4 0 C -1 1 3 2 6 0 Z" fill="#FFB347"/><path d="M5 0 C 3 -1.4 1 -1.4 0 0 C 1 0.8 3 0.8 5 0 Z" fill="#FFF0A0"/>',
        'drop': '<path d="M0 -6 C 3.6 -1.6 4.6 1 4.6 2.6 A 4.6 4.6 0 0 1 -4.6 2.6 C -4.6 1 -3.6 -1.6 0 -6 Z" fill="#5CC2FF"/><ellipse cx="-1.4" cy="1.6" rx="1" ry="1.6" fill="#FFFFFF" opacity="0.85"/>',
        'bubble': '<circle r="5.6" fill="#E4F6FF" fill-opacity="0.25" stroke="#7CC6EA" stroke-width="1.2"/><circle cx="-2" cy="-2" r="1.3" fill="#FFFFFF"/>',
        'bolt': '<defs><filter id="bg" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="0.9"/></filter></defs><path d="M-7 -1 L -2 -4 L 0 1 L 4 -2 L 7 1" fill="none" stroke="#22E1FF" stroke-width="2.6" filter="url(#bg)"/><path d="M-7 -1 L -2 -4 L 0 1 L 4 -2 L 7 1" fill="none" stroke="#FFFFFF" stroke-width="1" stroke-linejoin="round"/>',
        'leaf': D.leaf(0, 0, 0, 1.0, '#3DBE6C', '#1F6E3A').replace('translate(0 0)', ''),
        'petal': D.petal(0, 0, 0, 1.15, 1),
        'star': '<path d="M0 -7 Q 1.2 -1.2 7 0 Q 1.2 1.2 0 7 Q -1.2 1.2 -7 0 Q -1.2 -1.2 0 -7 Z" fill="#FFFFFF"/>',
        'flake': D.flake(0, 0, 1.15, 1),
        'wisp': '<defs><filter id="ws" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="1.3"/></filter></defs><path d="M-6 2 C -4 -4 2 -5 5 -2 C 3 -1 1 1 -1 4 Z" fill="#FFFFFF" filter="url(#ws)"/>',
        'ring': '<circle r="5.4" fill="none" stroke="#FFFFFF" stroke-width="1.4"/>',
    }
    for k, inner in P.items():
        sprite(svgwrap(inner, PART_VB), PART_VB, f'trails/{k}.png', 0.75, (0, 0), 'gear', 'a trail particle (12 units across; white ones are tinted)')

if __name__ == '__main__':
    rocks(); arrows(); specials(); particles()
    json.dump(ENTRIES, open(W + 'entries_b.json', 'w'), ensure_ascii=False, indent=1)
    print(len(ENTRIES), 'more sprites')
