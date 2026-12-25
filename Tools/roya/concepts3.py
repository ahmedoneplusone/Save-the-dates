"""رؤيا, refined: real plaited braids, a softer girl's face, shaded hair and fabric, finer embroidery.
Same canvas and transforms as حمودي's dress-up parts (viewBox 139 245 192 320)."""
import math, os
from concepts import inner, svg, head, body, SKIN, SKIN_D

HAIR, HAIR_D, HAIR_L = '#2B1B17', '#160D0B', '#5C3F36'
GOLD, GOLD_D, GOLD_L = '#F2C14E', '#C9962A', '#FFE29A'
INK = '#241A20'

def bez(p0, p1, p2, p3, t):
    u = 1 - t
    return tuple(u**3 * a + 3 * u * u * t * b + 3 * u * t * t * c + t**3 * d for a, b, c, d in zip(p0, p1, p2, p3))

# ---------------------------------------------------------------- hair

def braid(side, tie='#FF5FA2', length=1.0, lobes=8):
    """A three-strand plait: a smooth lock of hair over the ear runs into a plait of leaf-shaped lobes that lean left and
    right in turn and taper down, then a scrunchie and a soft brush end. side = -1 (screen left) or 1."""
    s = side
    # the lock from the temple over the ear into the top of the plait
    lock = ('<path d="M%.1f -14 C %.1f -6, %.1f 4, %.1f 14 L %.1f 16 C %.1f 6, %.1f -4, %.1f -12 Z" fill="%s"/>'
            % (s * 24, s * 35, s * 37, s * 34.4, s * 25.4, s * 25.6, s * 24.4, s * 20, HAIR)
            + '<path d="M%.1f -8 C %.1f 0, %.1f 6, %.1f 12" stroke="%s" stroke-width="1.4" fill="none" stroke-linecap="round" opacity="0.8"/>'
            % (s * 28, s * 31, s * 31.4, s * 31, HAIR_L))
    p0, p1, p2, p3 = (s * 29.6, 13), (s * 33, 24), (s * 34, 38 * length), (s * 32, 52 * length)
    pts = [bez(p0, p1, p2, p3, i / lobes) for i in range(lobes + 1)]
    out = []
    for i in reversed(range(lobes)):
        (x0, y0), (x1, y1) = pts[i], pts[i + 1]
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        ang = math.degrees(math.atan2(y1 - y0, x1 - x0)) - 90
        seg = math.hypot(x1 - x0, y1 - y0)
        w = 11 * (1 - 0.34 * i / lobes)
        k = 1 if i % 2 else -1
        # a leaf from the plait's middle line out to one edge and back down to the middle, leaning toward that edge
        h = seg * 1.7
        leaf = ('M%.2f %.2f C %.2f %.2f, %.2f %.2f, %.2f %.2f C %.2f %.2f, %.2f %.2f, %.2f %.2f Z'
                % (-k * w * 0.2, -h * 0.55, k * w * 0.62, -h * 0.5, k * w * 0.62, h * 0.1, k * w * 0.1, h * 0.5,
                   -k * w * 0.42, h * 0.2, -k * w * 0.5, -h * 0.2, -k * w * 0.2, -h * 0.55))
        out.append('<g transform="translate(%.2f %.2f) rotate(%.1f)"><path d="%s" fill="%s" stroke="%s" stroke-width="0.8" stroke-linejoin="round"/>'
                   '<path d="M%.2f %.2f C %.2f %.2f, %.2f %.2f, %.2f %.2f" stroke="%s" stroke-width="1" fill="none" stroke-linecap="round" opacity="0.85"/></g>'
                   % (cx, cy, ang, leaf, HAIR, HAIR_D, k * w * 0.02, -h * 0.3, k * w * 0.36, -h * 0.22, k * w * 0.36, h * 0.02, k * w * 0.12, h * 0.26, HAIR_L))
    ex, ey = p3
    w = 11 * 0.66
    tuft = ''.join('<path d="M%.2f %.2f Q %.2f %.2f %.2f %.2f Q %.2f %.2f %.2f %.2f Z" fill="%s"/>'
                   % (ex - w * 0.34 + d * 0.4, ey + 1, ex + d * 1.1, ey + 5.6, ex + d * 1.7 + s * 0.4, ey + 9.4, ex + d * 0.3, ey + 5.6, ex + w * 0.34 + d * 0.4, ey + 1, HAIR)
                   for d in (-2, 0, 2))
    tuft += '<path d="M%.2f %.2f q %.2f 2.6 %.2f 5.6" stroke="%s" stroke-width="0.9" fill="none" stroke-linecap="round"/>' % (ex - 0.4, ey + 2.4, s * 0.5, s * 1.2, HAIR_L)
    sc = ('<ellipse cx="%.2f" cy="%.2f" rx="%.2f" ry="3" fill="%s"/>' % (ex, ey, w * 0.66, tie)
          + ''.join('<path d="M%.2f %.2f q 0.5 2.2 0 4.2" stroke="#00000030" stroke-width="0.8" fill="none"/>' % (ex + k, ey - 2.1) for k in (-2.4, 0, 2.4))
          + '<ellipse cx="%.2f" cy="%.2f" rx="%.2f" ry="0.9" fill="#FFFFFF" opacity="0.5"/>' % (ex - 0.6, ey - 1.5, w * 0.34))
    return lock + ''.join(out) + tuft + sc

def hair_back(long=False):
    d = ('<path d="M-30 4 C -33 -20, -24 -38, 0 -40 C 24 -38, 33 -20, 30 4 C 31 %s, 28 %s, 20 %s L -20 %s C -28 %s, -31 %s, -30 4 Z" fill="%s"/>'
         % (((22, 34, 40, 40, 34, 22) if long else (14, 22, 26, 26, 22, 14)) + (HAIR,)))
    return d

def hair_front(parting=True, shine=True):
    """Hair over the forehead: a soft fringe swept to one side, with a shine."""
    g = ('<path d="M-29.6 -1 C -31.4 -21, -21 -37.4, 0 -38.4 C 21 -37.4, 31.4 -21, 29.6 -1 C 27 -10, 21 -16, 12 -17.6 '
         'C 4 -19, -6 -18, -14 -15 C -21 -12.4, -26.4 -7.6, -29.6 -1 Z" fill="%s"/>' % HAIR)
    g += '<path d="M14 -30 C 6 -24, -6 -19, -18 -15.6" stroke="%s" stroke-width="1" fill="none" opacity="0.7"/>' % HAIR_D
    g += '<path d="M20 -26 C 14 -21, 6 -18.6, -2 -18" stroke="%s" stroke-width="1" fill="none" opacity="0.7"/>' % HAIR_D
    if shine:
        g += '<path d="M-20 -28.6 C -14 -33.4, -7 -35.4, -1 -35.6" stroke="%s" stroke-width="2.4" fill="none" stroke-linecap="round" opacity="0.85"/>' % HAIR_L
        g += '<path d="M10 -34.6 C 14 -33.6, 17 -32, 19.6 -29.6" stroke="%s" stroke-width="1.6" fill="none" stroke-linecap="round" opacity="0.7"/>' % HAIR_L
    return g

def braids_hair(tie='#FF5FA2', band=None):
    back = head(hair_back())
    front = head(hair_front() + braid(-1, tie) + braid(1, tie)
                 + ('<path d="M-27.4 -21 C -18 -33, 18 -33, 27.4 -21" stroke="%s" stroke-width="3.6" fill="none" stroke-linecap="round"/>' % band if band else ''))
    return back, front

def low_ponytail(tie):
    """One soft ponytail over her shoulder (for under a cap)."""
    tail = ('<path d="M18 4 C 34 6, 40 22, 36 40 C 34 50, 30 56, 26 60 C 28 50, 29 40, 26 30 C 24 22, 20 14, 14 10 Z" fill="%s" stroke="%s" stroke-width="0.9"/>' % (HAIR, HAIR_D)
            + '<path d="M24 12 C 32 18, 34 30, 31 44" stroke="%s" stroke-width="1.6" fill="none" stroke-linecap="round" opacity="0.8"/>' % HAIR_L
            + '<path d="M21 16 C 27 24, 28 36, 27 48" stroke="%s" stroke-width="0.9" fill="none" opacity="0.8"/>' % HAIR_D
            + '<ellipse cx="22" cy="9" rx="5" ry="3.4" transform="rotate(30 22 9)" fill="%s"/>' % tie)
    return tail

# ---------------------------------------------------------------- face

def face_girl():
    f = inner('face_default')[:-4]
    f = f.replace('<path d="M-17 -9.1 Q -12 -11.1 -7 -9.3" fill="none" stroke="#2A1F25" stroke-width="3" stroke-linecap="round"></path>', '')
    f = f.replace('<path d="M7 -12.9 Q 12 -15.9 17 -13.5" fill="none" stroke="#2A1F25" stroke-width="3" stroke-linecap="round"></path>', '')
    # thin arched brows, an upper lid line with two small flicks, a little warmer blush
    f += '<path d="M-17.6 -9.4 Q -12.4 -13.4 -6.8 -10.4" fill="none" stroke="#3A2A2A" stroke-width="1.7" stroke-linecap="round"/>'
    f += '<path d="M6.8 -12.6 Q 12.4 -16.6 17.6 -12.8" fill="none" stroke="#3A2A2A" stroke-width="1.7" stroke-linecap="round"/>'
    for s, cx in ((-1, -11.5), (1, 11.5)):
        f += '<path d="M%.1f 0.9 Q %.1f -12.4 %.1f 0.9" fill="none" stroke="%s" stroke-width="1.8" stroke-linecap="round"/>' % (cx - 7.1, cx, cx + 7.1, INK)
        ox = cx + s * 6.8
        f += '<path d="M%.1f -0.6 q %.1f -1.2 %.1f -3.6" fill="none" stroke="%s" stroke-width="1.6" stroke-linecap="round"/>' % (ox, s * 1.8, s * 2.4, INK)
    f += '<ellipse cx="-19.5" cy="13.4" rx="4.6" ry="2.6" fill="#FF7B8E" opacity="0.35"/><ellipse cx="19.5" cy="13.4" rx="4.6" ry="2.6" fill="#FF7B8E" opacity="0.35"/>'
    return f + '</g>'

# ---------------------------------------------------------------- body

def legs_shoes(leg, shoe, trim='#FFFFFF'):
    one = ('<rect x="-8.6" y="-5.4" width="18.2" height="10.8" rx="5.4" fill="%s"/>'
           '<rect x="-8.6" y="1.6" width="18.2" height="3.8" rx="1.9" fill="%s"/>'
           '<ellipse cx="2" cy="-2.8" rx="4.4" ry="1.2" fill="#FFFFFF" opacity="0.35"/>' % (shoe, trim))
    legs = ''.join('<path d="M%s -16 L%s -5" stroke="%s" stroke-width="8" stroke-linecap="round"/>' % (x, x, leg) for x in (-7, 7))
    return legs + '<g transform="translate(-9 -4.4) scale(-1 1)">%s</g><g transform="translate(9 -4.4)">%s</g>' % (one, one)

def gown(c, shade, L=-12, f=26):
    """A long dress: lit from the left, the right side in shade, a soft fold and a light edge."""
    g = ('<path d="M-11 -68 C -16.5 -66.5, -19.6 -61, -20.6 -54 C -22.6 -42, -24.6 -30, -%s %s Q 0 %s %s %s C 24.6 -30, 22.6 -42, 20.6 -54 C 19.6 -61, 16.5 -66.5, 11 -68 Z" fill="%s"/>' % (f, L, L + 1.6, f, L, c)
         + '<path d="M8 -68 C 13.4 -58, 16.4 -42, 18.6 -30 C 19.6 -24, 20 -18, 20 %s Q 23 %s %s %s C 24.6 -30, 22.6 -42, 20.6 -54 C 19.6 -61, 16.5 -66.5, 11 -68 Z" fill="%s"/>' % (L, L + 0.6, f, L, shade)
         + '<path d="M-9 -40 C -10 -30, -11 -22, -12 %s" stroke="%s" stroke-width="1.2" fill="none" opacity="0.55" stroke-linecap="round"/>' % (L + 2, shade)
         + '<path d="M-18 -56 C -20 -46, -21.6 -36, -22.6 -26" stroke="#FFFFFF" stroke-width="1.6" fill="none" opacity="0.28" stroke-linecap="round"/>')
    return g

def hem(color, L=-12, w=2.6, f=25.6, y=3):
    return '<path d="M-%s %s Q 0 %s %s %s" fill="none" stroke="%s" stroke-width="%s"/>' % (f, L - y, L - y + 1.6, f, L - y, color, w)

def neck_embroidery(c, c2=None):
    g = '<path d="M-8.4 -66.4 Q 0 -53.4 8.4 -66.4" fill="none" stroke="%s" stroke-width="2.2" stroke-linecap="round"/>' % c
    for i, x in enumerate((-6.4, -3.4, 0, 3.4, 6.4)):
        y = -59 - (abs(x) / 8.4) ** 2 * 6.4
        g += '<path d="M%.1f %.1f l 1.4 2 l -1.4 2 l -1.4 -2 Z" fill="%s"/>' % (x, y + 0.6, c2 or c)
    return g

def arms(c, cuff=None, wide=False, cuff_w=None):
    w = 13.6 if wide else 10.6
    back = '<path d="M-13.6 -60 L-24 -48 L-17.6 -36" fill="none" stroke="%s" stroke-width="%s" stroke-linecap="round" stroke-linejoin="round"/>' % (c, w)
    front = '<path d="M13.6 -60 L27 -56 L31 -64" fill="none" stroke="%s" stroke-width="%s" stroke-linecap="round" stroke-linejoin="round"/>' % (c, w)
    if cuff:
        back += '<path d="M-21.4 -40.8 L -14.6 -38" stroke="%s" stroke-width="3.2" stroke-linecap="round"/>' % cuff
        front += '<path d="M26.4 -62.6 L 34.4 -64.2" stroke="%s" stroke-width="3.2" stroke-linecap="round"/>' % cuff
    back += '<circle cx="-17.6" cy="-36" r="5.4" fill="%s"/>' % SKIN
    front += ('<circle cx="31" cy="-66" r="5.4" fill="%s"/><rect x="25.8" y="-69.8" width="10.4" height="9.6" rx="4.4" fill="%s"/>'
              '<rect x="27.8" y="-76.8" width="4.4" height="8.6" rx="2.2" fill="%s"/>' % (SKIN, SKIN, SKIN))
    return back, front

# ---------------------------------------------------------------- head coverings

def shayla(c, shade, edge=None, pin=GOLD):
    back = head('<path d="M-38 14 C -42 -14, -30 -44, 0 -46 C 30 -44, 42 -14, 38 14 C 40 34, 34 52, 22 60 L -22 60 C -34 52, -40 34, -38 14 Z" fill="%s"/>' % shade)
    face_hole = 'M-27.6 -2 C -29 10, -28 22, -24 30 C -12 40, 12 40, 24 30 C 28 22, 29 10, 27.6 -2 C 25.4 -20, 15 -31, 0 -31.6 C -15 -31, -25.4 -20, -27.6 -2 Z'
    front = head('<path d="M-36.4 6 C -38 -20, -26 -42, 0 -43.4 C 26 -42, 38 -20, 36.4 6 C 37 22, 34 30, 30 34 L 31 46 C 16 54, -16 54, -31 46 L -30 34 C -34 30, -37 22, -36.4 6 Z %s" fill="%s" fill-rule="evenodd"/>' % (face_hole, c)
                 # folds: the drape over the head and under the chin
                 + '<path d="M-33 -6 C -31 -24, -20 -37, -6 -40" stroke="%s" stroke-width="1.3" fill="none" opacity="0.7"/>' % shade
                 + '<path d="M33 -6 C 32 10, 31 22, 28.6 31" stroke="%s" stroke-width="1.3" fill="none" opacity="0.7"/>' % shade
                 + '<path d="M-26 40 C -12 46, 12 46, 26 40" stroke="%s" stroke-width="1.3" fill="none" opacity="0.7"/>' % shade
                 + '<path d="M-24 -36 C -18 -41, -10 -43, -2 -43" stroke="#FFFFFF" stroke-width="1.8" fill="none" opacity="0.3" stroke-linecap="round"/>'
                 + ('<path d="M-27.6 -2 C -25.4 -20, -15 -31, 0 -31.6 C 15 -31, 25.4 -20, 27.6 -2" fill="none" stroke="%s" stroke-width="2"/>'
                    '<path d="M-31 46 C -16 54, 16 54, 31 46" fill="none" stroke="%s" stroke-width="2"/>' % (edge, edge) if edge else '')
                 + ('<circle cx="25.6" cy="34" r="2.3" fill="%s"/><circle cx="25" cy="33.4" r="0.8" fill="#FFFFFF" opacity="0.7"/>' % pin if pin else ''))
    return back, front

def bukhnaq():
    back = head('<path d="M-38 12 C -42 -16, -30 -44, 0 -46 C 30 -44, 42 -16, 38 12 C 40 40, 34 62, 24 72 L -24 72 C -34 62, -40 40, -38 12 Z" fill="#17131B"/>')
    hole = 'M-27.6 -2 C -29 10, -28 22, -24 30 C -12 40, 12 40, 24 30 C 28 22, 29 10, 27.6 -2 C 25.4 -20, 15 -31, 0 -31.6 C -15 -31, -25.4 -20, -27.6 -2 Z'
    g = ('<path d="M-36.4 6 C -38 -20, -26 -42, 0 -43.4 C 26 -42, 38 -20, 36.4 6 C 37 22, 34 30, 30 34 L 33 66 C 16 76, -16 76, -33 66 L -30 34 C -34 30, -37 22, -36.4 6 Z %s" fill="#221D27" fill-rule="evenodd"/>' % hole
         + '<path d="M-27.6 -2 C -25.4 -20, -15 -31, 0 -31.6 C 15 -31, 25.4 -20, 27.6 -2" fill="none" stroke="%s" stroke-width="3.2"/>' % GOLD
         + '<path d="M-27.6 -2 C -25.4 -20, -15 -31, 0 -31.6 C 15 -31, 25.4 -20, 27.6 -2" fill="none" stroke="%s" stroke-width="1" stroke-dasharray="1.4 2"/>' % GOLD_D)
    # a scatter of gold sequins on the hood and a woven panel on the chest
    for x, y in [(-30, -14), (-25, -28), (-14, -37.6), (0, -40), (14, -37.6), (25, -28), (30, -14), (-32, 2), (32, 2), (-32, 18), (32, 18)]:
        g += '<circle cx="%s" cy="%s" r="1.3" fill="%s"/>' % (x, y, GOLD)
    g += '<path d="M-31.6 50 C -14 58, 14 58, 31.6 50" fill="none" stroke="%s" stroke-width="2.6"/>' % GOLD
    for i, x in enumerate(range(-20, 21, 8)):
        g += '<path d="M%s 57 l 3.4 -4.4 l 3.4 4.4 l -3.4 4.4 Z" fill="%s"/><circle cx="%s" cy="57" r="0.9" fill="#D63A5A"/>' % (x - 3.4, GOLD, x)
    g += '<path d="M-33 66 C -16 76, 16 76, 33 66" fill="none" stroke="%s" stroke-width="2.2"/>' % GOLD_D
    g += ''.join('<path d="M%s %s l 0 3.6" stroke="%s" stroke-width="1.2"/><circle cx="%s" cy="%s" r="1.3" fill="%s"/>' % (x, 70.4 + abs(x) * -0.12, GOLD, x, 75 + abs(x) * -0.12, GOLD)
                 for x in range(-24, 25, 6))
    return back, head(g)

def garangao_cap(cap='#D63A5A'):
    g = ('<path d="M-25 -23 C -25.6 -39, -14 -46.6, 0 -46.6 C 14 -46.6, 25.6 -39, 25 -23 Q 0 -29.6 -25 -23 Z" fill="%s"/>' % cap
         + '<path d="M-21 -37 C -12 -43, 12 -43, 21 -37" stroke="#FFFFFF" stroke-width="1.6" fill="none" opacity="0.3"/>'
         + '<path d="M-25 -23 Q 0 -29.6 25 -23" fill="none" stroke="%s" stroke-width="3"/>' % GOLD
         + ''.join('<circle cx="%s" cy="%s" r="1.2" fill="%s"/>' % (x, -26.4 + abs(x) * 0.04, GOLD_L) for x in range(-20, 21, 5))
         + '<path d="M-5.4 -40 l 5.4 -6.4 l 5.4 6.4 l -5.4 6.4 Z" fill="%s" stroke="%s" stroke-width="0.7"/><circle cx="0" cy="-40" r="1.6" fill="#2E9C5E"/>' % (GOLD, GOLD_D))
    # chains of little gold coins down to the shoulders, following the head
    for x0, x1, x2 in ((-24.4, -36, -38), (-19, -30, -32.6), (19, 30, 32.6), (24.4, 36, 38)):
        g += '<path d="M%s -25 Q %s -2 %s 24" fill="none" stroke="%s" stroke-width="1.1"/>' % (x0, x1, x2, GOLD_D)
        for t in (0.25, 0.5, 0.75, 1.0):
            u = 1 - t
            x = u * u * x0 + 2 * u * t * x1 + t * t * x2
            y = u * u * -25 + 2 * u * t * -2 + t * t * 24
            r = 2.6 if t == 1 else 1.5
            g += '<circle cx="%.1f" cy="%.1f" r="%.1f" fill="%s" stroke="%s" stroke-width="0.6"/>' % (x, y, r, GOLD, GOLD_D)
    return g

def sport_cap(c, brim, logo):
    return ('<path d="M-31 -14 C -31 -34, -18 -44, 0 -44.6 C 18 -44, 31 -34, 31 -14 Z" fill="%s"/>' % c
            + '<path d="M-31 -14 C -26 -9, 4 -8, 12 -11 C 22 -12, 34 -16, 44 -12 C 40 -18, 32 -19, 31 -14 Z" fill="%s"/>' % brim
            + '<path d="M0 -44.6 L 0 -16 M-17 -40 C -12 -30, -12 -22, -14 -15 M17 -40 C 12 -30, 12 -22, 14 -15" stroke="#00000022" stroke-width="1" fill="none"/>'
            + '<circle cx="0" cy="-44" r="2.4" fill="%s"/>' % brim
            + '<path d="M-8 -30 l 3 -6 l 3 6 l 3 -6 l 3 6" stroke="%s" stroke-width="1.8" fill="none" stroke-linejoin="round" stroke-linecap="round"/>' % logo)

def sport_hijab(c, shade, band):
    """A pull-on sports hijab: fitted round the face, a short cape over the shoulders, a stripe across the top."""
    back = head('<path d="M-35 6 C -38 -20, -27 -42, 0 -43.6 C 27 -42, 38 -20, 35 6 C 36 22, 33 32, 26 38 L -26 38 C -33 32, -36 22, -35 6 Z" fill="%s"/>' % shade)
    hole = 'M-27.6 -2 C -29 10, -28 22, -24 30 C -12 40, 12 40, 24 30 C 28 22, 29 10, 27.6 -2 C 25.4 -20, 15 -31, 0 -31.6 C -15 -31, -25.4 -20, -27.6 -2 Z'
    front = head('<path d="M-35 6 C -36.6 -20, -25 -41, 0 -42.4 C 25 -41, 36.6 -20, 35 6 C 35 18, 33 28, 29 34 L 31 44 C 16 52, -16 52, -31 44 L -29 34 C -33 28, -35 18, -35 6 Z %s" fill="%s" fill-rule="evenodd"/>' % (hole, c)
                 + '<path d="M-31.6 -14 C -24 -30, 24 -30, 31.6 -14" fill="none" stroke="%s" stroke-width="3.2"/>' % band
                 + '<path d="M-27.6 -2 C -25.4 -20, -15 -31, 0 -31.6 C 15 -31, 25.4 -20, 27.6 -2" fill="none" stroke="%s" stroke-width="1.4"/>' % shade
                 + '<path d="M-27 40 C -14 46, 14 46, 27 40" stroke="%s" stroke-width="1.2" fill="none"/>' % shade
                 + '<path d="M-24 -36 C -18 -40, -10 -42, -2 -42" stroke="#FFFFFF" stroke-width="1.8" fill="none" opacity="0.3" stroke-linecap="round"/>')
    return back, front

def palm(x, y, c, k=1.0):
    """A small date palm: a curved trunk and five fronds."""
    g = '<path d="M%.1f %.1f C %.1f %.1f, %.1f %.1f, %.1f %.1f" stroke="%s" stroke-width="%.1f" fill="none" stroke-linecap="round"/>' % (
        x, y, x + 1 * k, y - 5 * k, x - 0.6 * k, y - 10 * k, x + 0.4 * k, y - 14 * k, c, 1.8 * k)
    tx, ty = x + 0.4 * k, y - 14 * k
    for dx, dy, cx, cy in ((-7, 2.4, -4, -3), (7, 2.4, 4, -3), (-6, -3.6, -3, -5), (6, -3.6, 3, -5), (0.6, -6, -0.6, -5)):
        g += '<path d="M%.1f %.1f Q %.1f %.1f %.1f %.1f" stroke="%s" stroke-width="%.1f" fill="none" stroke-linecap="round"/>' % (
            tx, ty, tx + cx * k, ty + cy * k, tx + dx * k, ty + dy * k, c, 1.6 * k)
    g += ''.join('<circle cx="%.1f" cy="%.1f" r="%.1f" fill="%s"/>' % (tx + d * k, ty + 1.6 * k, 0.9 * k, c) for d in (-1.4, 0, 1.4))
    return g

# ---------------------------------------------------------------- the looks

def look(kind):
    shadow, headbase = inner('shadow'), inner('head_base')
    over = ''
    hb, hf = '', ''
    if kind == 'braids':            # A: ضفاير وجلابية وردية
        hb, hf = braids_hair('#FFC233', band='#FF5FA2')
        c, sh, leg, shoe = '#E2457F', '#C2346A', '#C2346A', '#FFFFFF'
        t = gown(c, sh) + hem(GOLD) + neck_embroidery(GOLD, '#FFFFFF')
        t += ''.join('<circle cx="%s" cy="-19" r="1.6" fill="%s"/>' % (x, GOLD) for x in range(-20, 21, 5))
        ba, fa = arms(c, cuff=GOLD)
    elif kind == 'garangao':        # D: بخنق القرقيعان
        hb, hf = bukhnaq()
        c, sh, leg, shoe = '#F28C28', '#D9711A', '#D9711A', '#D63A5A'
        t = gown(c, sh) + hem(GOLD) + hem('#2E9C5E', w=1.8, y=-1)
        ba, fa = arms(c, cuff=GOLD)
    elif kind == 'cap':             # E: طاقية القرقيعان والضفاير
        hb, hf = braids_hair('#2E9C5E')
        hf += head(garangao_cap())
        c, sh, leg, shoe = '#6A3FB5', '#55309A', '#55309A', GOLD
        t = gown(c, sh) + hem(GOLD) + neck_embroidery(GOLD, '#E2457F')
        t += '<rect x="-4.2" y="-58" width="8.4" height="44" rx="2" fill="#E2457F"/>'
        t += ''.join('<path d="M0 %s l 2.4 2.8 l -2.4 2.8 l -2.4 -2.8 Z" fill="%s"/>' % (y, GOLD) for y in range(-56, -18, 6))
        ba, fa = arms(c, cuff='#E2457F')
    elif kind == 'nashl':           # F: ثوب النشل
        hb, hf = braids_hair('#F2C14E')
        hf += head('<path d="M-25 -24 Q 0 -40 25 -24" fill="none" stroke="%s" stroke-width="3" stroke-linecap="round"/>' % GOLD
                   + ''.join('<circle cx="%s" cy="%.1f" r="1.9" fill="#FFFFFF" stroke="%s" stroke-width="0.5"/>' % (x, -33.6 + (x / 16.0) ** 2 * 6, GOLD_D) for x in (-16, -8, 0, 8, 16)))
        c, sh, leg, shoe = '#1F8A70', '#17705A', '#17705A', GOLD
        t = gown(c, sh) + hem(GOLD)
        over = ('<path d="M-12 -69 L -35 -60 L -31 -10 Q 0 -6.6 31 -10 L 35 -60 L 12 -69 Z" fill="#F0A93A" opacity="0.5"/>'
                + '<path d="M-12 -69 L -35 -60 L -31 -10 Q 0 -6.6 31 -10 L 35 -60 L 12 -69" fill="none" stroke="%s" stroke-width="1.6"/>' % GOLD
                + ''.join('<path d="M%.1f %.1f l 1.4 -1.8 l 1.4 1.8 l -1.4 1.8 Z" fill="%s"/>' % (x - 1.4, y, GOLD)
                          for x in range(-27, 30, 6) for y in range(-55, -12, 7) if not (abs(x) < 10 and y < -50))
                + neck_embroidery(GOLD))
        ba, fa = arms('#F0A93A', wide=True, cuff=GOLD)
    elif kind == 'abaya':           # G: عباية وشيلة
        hb, hf = shayla('#211D26', '#15121A', edge='#E2457F', pin='#E2457F')
        c, sh, leg, shoe = '#25222C', '#1A1820', '#1A1820', '#FFFFFF'
        t = gown(c, sh, f=27)
        t += '<path d="M0 -60 L 0 -12" stroke="#E2457F" stroke-width="1.8"/>' + hem('#E2457F', w=2)
        t += ''.join('<circle cx="%s" cy="-14.6" r="1" fill="#FFFFFF" opacity="0.8"/>' % x for x in range(-22, 23, 4))
        ba, fa = arms(c, cuff='#E2457F')
    elif kind == 'national':        # H: اليوم الوطني
        hb, hf = shayla('#FFFFFF', '#DCE4DE', edge='#1C8C4E', pin=GOLD)
        c, sh, leg, shoe = '#1C8C4E', '#15723F', '#15723F', '#FFFFFF'
        t = gown(c, sh) + hem('#FFFFFF') + hem(GOLD, w=1.4, y=-0.6)
        t += palm(-11, -18, '#FFFFFF', 0.95) + palm(11, -18, '#FFFFFF', 0.95)
        ba, fa = arms(c, cuff='#FFFFFF')
    elif kind == 'sadu':            # I: جلابية السدو
        hb, hf = braids_hair('#B3262E', band='#B3262E')
        c, sh, leg, shoe = '#F4E6CC', '#E2CFAE', '#B3262E', '#B3262E'
        t = gown(c, sh)
        t += '<rect x="-5.4" y="-62" width="10.8" height="47" fill="#FFFFFF"/><path d="M-5.4 -62 V -15 M5.4 -62 V -15" stroke="#22202A" stroke-width="1"/>'
        t += ''.join('<path d="M-4 %s l 4 -2.6 l 4 2.6 l -4 2.6 Z" fill="%s"/>' % (y, '#B3262E' if i % 2 else '#22202A') for i, y in enumerate(range(-58, -17, 5)))
        t += '<path d="M-25.6 -17 Q 0 -15.4 25.6 -17 L 26 -12 Q 0 -10.4 -26 -12 Z" fill="#B3262E"/>'
        t += ''.join('<path d="M%s -16 l 2.4 1.8 l -2.4 1.8 l -2.4 -1.8 Z" fill="#F4E6CC"/>' % x for x in range(-21, 24, 6))
        t += ''.join('<path d="M%s -16.6 l 0 4" stroke="#22202A" stroke-width="0.8"/>' % (x + 3) for x in range(-21, 21, 6))
        ba, fa = arms(c, cuff='#B3262E')
    elif kind == 'sport':           # J: دوري الحواري
        hb, hf = sport_hijab('#1E3A8A', '#16306F', '#FFC233')
        c, sh, leg, shoe = '#FFC233', '#E8A817', '#1E3A8A', '#FFFFFF'
        t = ('<path d="M-13 -36 L -12 -13 L -2 -13 L 0 -30 L 2 -13 L 12 -13 L 13 -36 Z" fill="#1E3A8A"/>'
             + '<path d="M-12.4 -34 L -11.4 -14 M12.4 -34 L 11.4 -14" stroke="#FFFFFF" stroke-width="1.4"/>')
        t += gown(c, sh, L=-34, f=22)
        t += '<path d="M-22 -37 Q 0 -35 22 -37" stroke="#1E3A8A" stroke-width="2.6" fill="none"/>'
        t += '<path d="M-6 -66 L 0 -60 L 6 -66" stroke="#1E3A8A" stroke-width="2.4" fill="none" stroke-linejoin="round"/>'
        t += '<circle cx="-9" cy="-50" r="4.2" fill="#FFFFFF"/><path d="M-9 -54.2 l 0 2.4 M-12.6 -51.6 l 2 1 M-5.4 -51.6 l -2 1 M-11.4 -46.6 l 1.2 -1.6 M-6.6 -46.6 l -1.2 -1.6" stroke="#22202A" stroke-width="1"/>'
        ba, fa = arms(c, cuff='#1E3A8A')
    else:                           # K: الكشتة
        hb, hf = shayla('#8E2A4A', '#73203B', edge=GOLD, pin=GOLD)
        c, sh, leg, shoe = '#8E2A4A', '#73203B', '#73203B', '#5A3A28'
        t = gown(c, sh) + hem(GOLD, w=1.8)
        over = ('<path d="M-12 -69 L -25 -62 L -28 -16 L -6 -16 L -4 -60 Z" fill="#8A5A34"/>'
                + '<path d="M12 -69 L 25 -62 L 28 -16 L 6 -16 L 4 -60 Z" fill="#74482A"/>'
                + '<path d="M-12 -69 L -4 -60 L -6 -16 L -10.4 -16 L -9.4 -58 L -15.4 -66 Z" fill="#F3E3C6"/>'
                + '<path d="M12 -69 L 4 -60 L 6 -16 L 10.4 -16 L 9.4 -58 L 15.4 -66 Z" fill="#EAD7B4"/>'
                + ''.join('<path d="M%s %s q 1 1.4 0 2.8" stroke="#D8C29C" stroke-width="0.8" fill="none"/>' % (x, y) for x in (-8, 8) for y in range(-56, -20, 6))
                + '<path d="M-28 -18 L -6 -18 M6 -18 L 28 -18" stroke="#F3E3C6" stroke-width="3.2"/>'
                + '<path d="M-24 -50 L -12 -50 M12 -50 L 24 -50" stroke="%s" stroke-width="1.2" opacity="0.7"/>' % GOLD)
        ba, fa = arms('#8A5A34', cuff='#F3E3C6')
    g = (shadow + hb + body(legs_shoes(leg, shoe) + t + over + ba) + headbase + face_girl() + hf + body(fa))
    return svg(g)

LOOKS = [('braids', 'A: ضفاير'), ('cap', 'E: طاقية القرقيعان'), ('sadu', 'I: جلابية السدو'), ('nashl', 'F: ثوب النشل'),
         ('garangao', 'D: بخنق القرقيعان'), ('abaya', 'G: عباية وشيلة'), ('national', 'H: اليوم الوطني'), ('sport', 'J: دوري الحواري'),
         ('kashta', 'K: فروة الكشتة')]

if __name__ == '__main__':
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out')
    for k, _ in LOOKS:
        open(os.path.join(out, 'roya3_%s.svg' % k), 'w').write(look(k))
    print('ok')
