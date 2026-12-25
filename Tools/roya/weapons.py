"""رؤيا's tools (update 1.7): المهفّة (a woven palm-frond fan on a stick) held up in play like the fork, its shop picture,
التيلة's shop picture, her glass marble in flight and her صرّة at her hip. Drawn as SVG, rendered with rsvg-convert."""
import json, os, subprocess, sys
OUT = sys.argv[1]
os.makedirs(os.path.join(OUT, 'weapons'), exist_ok=True); os.makedirs(os.path.join(OUT, 'ammo'), exist_ok=True)
entries = []

def put(name, w, h, body, pivot, note, vb=None):
    vb = vb or '0 0 %d %d' % (w, h)
    s = '<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="%s">%s</svg>' % (w, h, vb, body)
    p = os.path.join(OUT, name)
    open(p + '.svg', 'w').write(s)
    subprocess.run(['rsvg-convert', '-w', str(w), '-h', str(h), p + '.svg', '-o', p + '.png'], check=True)
    entries.append({'name': name, 'file': name + '.png', 'category': 'gear', 'width': w, 'height': h, 'pxPerUnit': 6.0,
                    'pivot': {'x': pivot[0], 'y': pivot[1]}, 'notes': note, 'svg': name + '.svg'})

def fan(x0, y0, k):
    """The fan in units: the handle from (x0, y0) up, the woven blade to the right of its top. k: px a unit."""
    def P(x, y): return '%.1f %.1f' % ((x0 + x) * k, (y0 - y) * k)
    g = []
    # the handle: palm rib, wrapped with cloth at the grip
    g.append('<path d="M%s L%s" stroke="#9A6A2E" stroke-width="%.1f" stroke-linecap="round"/>' % (P(0, -8), P(0, 25), 2.6 * k))
    g.append('<path d="M%s L%s" stroke="#C9963F" stroke-width="%.1f" stroke-linecap="round"/>' % (P(-0.5, -7), P(-0.5, 24), 1.0 * k))
    g.append('<path d="M%s L%s" stroke="#E2457F" stroke-width="%.1f" stroke-linecap="round"/>' % (P(0, -5), P(0, -1), 3.6 * k))
    g.append('<path d="M%s L%s M%s L%s" stroke="#C2346A" stroke-width="%.1f"/>' % (P(-1.8, -4), P(1.8, -3), P(-1.8, -2.4), P(1.8, -1.4), 0.6 * k))
    # the blade: a square of woven خوص, a little pillowy, with a red cloth edge
    bx, by, bw, bh = 1.0, 6.0, 18.0, 18.0
    blade = 'M%s C%s %s %s C%s %s %s C%s %s %s C%s %s %s Z' % (
        P(bx, by), P(bx + 6, by - 1.2), P(bx + 12, by - 1.2), P(bx + bw, by),
        P(bx + bw + 1.2, by + 6), P(bx + bw + 1.2, by + 12), P(bx + bw, by + bh),
        P(bx + 12, by + bh + 1.2), P(bx + 6, by + bh + 1.2), P(bx, by + bh),
        P(bx, by + 12), P(bx, by + 6), P(bx, by))
    g.append('<defs><clipPath id="b%d"><path d="%s"/></clipPath></defs>' % (k * 10, blade))
    g.append('<path d="%s" fill="#E7C98A"/>' % blade)
    # the weave: diagonal bands, some dyed pink and green as in the old fans
    weave = []
    cols = ['#D9B06A', '#E7C98A', '#E2457F', '#E7C98A', '#D9B06A', '#2E9C5E', '#E7C98A']
    for i in range(-14, 16):
        c = cols[i % len(cols)]
        weave.append('<path d="M%s L%s" stroke="%s" stroke-width="%.1f" opacity="0.9"/>' % (P(bx + i * 1.6, by - 2), P(bx + i * 1.6 + 24, by + bh + 2), c, 0.9 * k))
    for i in range(-14, 16):
        weave.append('<path d="M%s L%s" stroke="#B88A46" stroke-width="%.1f" opacity="0.35"/>' % (P(bx + i * 1.6 + 24, by - 2), P(bx + i * 1.6, by + bh + 2), 0.5 * k))
    g.append('<g clip-path="url(#b%d)">%s</g>' % (k * 10, ''.join(weave)))
    g.append('<path d="%s" fill="none" stroke="#C0392B" stroke-width="%.1f"/>' % (blade, 1.5 * k))
    g.append('<path d="%s" fill="none" stroke="#F2C14E" stroke-width="%.1f" stroke-dasharray="%.1f %.1f"/>' % (blade, 0.5 * k, 1.2 * k, 1.2 * k))
    # a tassel at the far corner
    tx, ty = bx + bw + 0.4, by + bh + 0.4
    g.append('<path d="M%s l %.1f %.1f M%s l %.1f %.1f M%s l %.1f %.1f" stroke="#E2457F" stroke-width="%.1f" stroke-linecap="round"/>' % (
        P(tx, ty), 1.2 * k, -3.6 * k, P(tx, ty), 2.6 * k, -2.8 * k, P(tx, ty), 0.2 * k, -4.0 * k, 0.6 * k))
    g.append('<circle cx="%.1f" cy="%.1f" r="%.1f" fill="#F2C14E"/>' % ((x0 + tx) * k, (y0 - ty) * k, 0.9 * k))
    return ''.join(g)

# play piece: 6 px a unit, grip (the pivot) 10 units from the left, 10 up from the bottom
put('weapons/fork_rw_fan', 192, 228, fan(10, 28, 6), (60, 60), 'المهفّة (رؤيا, 1.7): the fan held in play, no bands; pivot at the grip (Tools/roya/weapons.py)')
# shop picture (the size of the fork's): the fan bigger, upright
put('weapons/rw_fan', 253, 372, fan(3.6, 28.5, 9.5), (126.5, 186), 'المهفّة: shop and level-card picture')

def marble(cx, cy, r, base='#3FA9F5', swirl='#FFB020', deep='#1E6FB8'):
    return ('<defs><radialGradient id="m%d" cx="35%%" cy="30%%" r="75%%"><stop offset="0" stop-color="#E6F6FF"/><stop offset="0.45" stop-color="%s"/>'
            '<stop offset="1" stop-color="%s"/></radialGradient></defs>' % (int(cx * 7 + cy), base, deep)
            + '<circle cx="%.1f" cy="%.1f" r="%.1f" fill="url(#m%d)"/>' % (cx, cy, r, int(cx * 7 + cy))
            + '<path d="M%.1f %.1f C %.1f %.1f, %.1f %.1f, %.1f %.1f C %.1f %.1f, %.1f %.1f, %.1f %.1f" fill="%s" opacity="0.9"/>' % (
                cx - r * 0.5, cy + r * 0.25, cx - r * 0.2, cy - r * 0.35, cx + r * 0.25, cy - r * 0.1, cx + r * 0.45, cy - r * 0.45,
                cx + r * 0.2, cy + r * 0.05, cx - r * 0.1, cy + r * 0.35, cx - r * 0.5, cy + r * 0.25, swirl)
            + '<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#FFFFFF" opacity="0.85" transform="rotate(-30 %.1f %.1f)"/>' % (
                cx - r * 0.35, cy - r * 0.42, r * 0.28, r * 0.16, cx - r * 0.35, cy - r * 0.42)
            + '<circle cx="%.1f" cy="%.1f" r="%.1f" fill="none" stroke="#0E3E6E" stroke-opacity="0.35" stroke-width="%.1f"/>' % (cx, cy, r - 1, max(1.2, r * 0.05)))

put('ammo/marble_tila', 142, 142, marble(71, 71, 42), (71, 71), 'التيلة (رؤيا, 1.7): her glass marble in flight, the size of a حصاة')
icon = ('<ellipse cx="126" cy="300" rx="104" ry="34" fill="none" stroke="#C9963F" stroke-width="7" stroke-dasharray="16 10" opacity="0.8"/>'
        + marble(90, 210, 52) + marble(170, 236, 40, '#FF5FA2', '#FFFFFF', '#C2346A') + marble(140, 120, 46, '#3DBE6C', '#FFE29A', '#1F7A44')
        )
put('weapons/rw_tila', 253, 372, icon, (126.5, 186), 'التيلة: shop and level-card picture (three marbles and the ring they are played in)')
sarra = ('<path d="M18 40 C 8 60, 10 92, 30 98 L 70 98 C 90 92, 92 60, 82 40 Z" fill="#E2457F"/>'
         '<path d="M22 46 C 16 62, 18 86, 32 92" stroke="#FF8FB8" stroke-width="5" fill="none" stroke-linecap="round"/>'
         '<path d="M18 40 C 30 30, 70 30, 82 40 C 70 46, 30 46, 18 40 Z" fill="#C2346A"/>'
         '<path d="M30 30 Q 50 20 70 30" stroke="#F2C14E" stroke-width="5" fill="none" stroke-linecap="round"/>'
         '<path d="M50 8 L 50 30" stroke="#9A6A2E" stroke-width="4" stroke-linecap="round"/>'
         + ''.join('<circle cx="%d" cy="70" r="3.5" fill="#F2C14E"/>' % x for x in (34, 50, 66)))
put('weapons/pouch_roya', 99, 102, sarra, (49.5, 95.42), 'Her صرّة at her hip, for the مهفّة and the التيلة alike; pivot where it hangs')
json.dump(entries, open(os.path.join(OUT, 'manifest_weapons.json'), 'w'), ensure_ascii=False, indent=1)
print(len(entries))
