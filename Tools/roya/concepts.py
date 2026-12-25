"""رؤيا: three first looks for the playable sister, drawn in the same canvas and style as حمودي's dress-up parts
(768 x 1280 px, viewBox 139 245 192 320; head group and body group transforms as in head_base.svg and body_*.svg)."""
import os
P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'art', 'out', 'shop', 'parts')
HEAD = 'matrix(1.997259 -0.104672 0.104672 1.997259 235 360)'
BODY = 'matrix(2 0 0 2 235 546)'
SKIN, SKIN_D = '#E9AC82', '#D08C63'

def inner(name):
    s = open(os.path.join(P, name + '.svg')).read()
    return s[s.index('>') + 1: s.rindex('</svg>')]

def svg(*layers):
    return '<svg xmlns="http://www.w3.org/2000/svg" width="768" height="1280" viewBox="139 245 192 320">' + ''.join(layers) + '</svg>'

def head(g): return '<g transform="%s">%s</g>' % (HEAD, g)
def body(g): return '<g transform="%s">%s</g>' % (BODY, g)

def shoes(c, trim='#FFFFFF'):
    one = ('<rect x="-8.6" y="-5.4" width="18.2" height="10.8" rx="5.4" fill="%s"/>'
           '<rect x="-8.6" y="1.6" width="18.2" height="3.8" rx="1.9" fill="%s"/>' % (c, trim))
    legs = ('<path d="M-7 -16 L-7 -5" stroke="#E9AC82" stroke-width="7.4" stroke-linecap="round"/>'
            '<path d="M7 -16 L7 -5" stroke="#E9AC82" stroke-width="7.4" stroke-linecap="round"/>')
    return legs + '<g transform="translate(-9 -4.4) scale(-1 1)">%s</g><g transform="translate(9 -4.4)">%s</g>' % (one, one)

def dress(c, shade, trim, length=-13):
    # a long jalabiya: shoulders at y -68, flaring to just above the shoes
    L = length
    return ('<path d="M-11 -68 C -16.5 -66.5, -19.6 -61, -20.6 -54 C -22.6 -42, -24.6 -30, -26 %s Q 0 %s 26 %s C 24.6 -30, 22.6 -42, 20.6 -54 C 19.6 -61, 16.5 -66.5, 11 -68 Z" fill="%s"/>' % (L, L + 1.6, L, c)
            + '<path d="M8 -68 C 13.4 -58, 16.4 -42, 18.6 -30 C 19.6 -24, 20 -18, 20 %s Q 23 %s 26 %s C 24.6 -30, 22.6 -42, 20.6 -54 C 19.6 -61, 16.5 -66.5, 11 -68 Z" fill="%s"/>' % (L, L + 0.6, L, shade)
            + '<path d="M-25.6 %s Q 0 %s 25.6 %s" fill="none" stroke="%s" stroke-width="2.6"/>' % (L - 3, L - 1.4, L - 3, trim))

def neckline(trim):
    dots = ''.join('<circle cx="%.1f" cy="%.1f" r="1.05" fill="%s"/>' % (x, -64 + abs(x) * -0.05 + (8 - abs(x)) * 0.9, trim) for x in (-8, -5.5, -3, 0, 3, 5.5, 8))
    return ('<ellipse cx="0" cy="-64.6" rx="11.4" ry="3.2" fill="#00000022"/>'
            '<path d="M-8 -66 Q 0 -54 8 -66" fill="none" stroke="%s" stroke-width="1.8"/>' % trim + dots)

def arms(c):
    back = ('<path d="M-13.6 -60 L-24 -48 L-17.6 -36" fill="none" stroke="%s" stroke-width="10.6" stroke-linecap="round" stroke-linejoin="round"/>'
            '<circle cx="-17.6" cy="-36" r="5.4" fill="%s"/>' % (c, SKIN))
    front = ('<path d="M13.6 -60 L27 -56 L31 -64" fill="none" stroke="%s" stroke-width="10.6" stroke-linecap="round" stroke-linejoin="round"/>'
             '<circle cx="31" cy="-66" r="5.4" fill="%s"/><rect x="25.8" y="-69.8" width="10.4" height="9.6" rx="4.4" fill="%s"/>'
             '<rect x="27.8" y="-76.8" width="4.4" height="8.6" rx="2.2" fill="%s"/>' % (c, SKIN, SKIN, SKIN))
    return back, front

def face_girl():
    f = inner('face_default')
    lashes = ('<path d="M-17.6 -2.6 L-20.6 -4.8 M-16.6 -5.2 L-19 -8 M-14.6 -7.4 L-16 -10.4" stroke="#241A20" stroke-width="1.5" stroke-linecap="round"/>'
              '<path d="M17.6 -2.6 L20.6 -4.8 M16.6 -5.2 L19 -8 M14.6 -7.4 L16 -10.4" stroke="#241A20" stroke-width="1.5" stroke-linecap="round"/>')
    # softer brows: drop his thick brows, draw thin arched ones
    f = f.replace('stroke-width="3"', 'stroke-width="1.9"')
    return f.replace('</g>', lashes + '</g>', 1) if False else f[:-4] + lashes + '</g>'

HAIR = '#2A1A16'

def braids():
    back = head('<path d="M-30 4 C -33 -20, -24 -38, 0 -40 C 24 -38, 33 -20, 30 4 Z" fill="%s"/>' % HAIR)
    def braid(sx):
        seg = ''.join('<ellipse cx="%.1f" cy="%.1f" rx="5.6" ry="4.6" fill="%s"/><path d="M%.1f %.1f q %.1f 2 %.1f 4" stroke="#3D2A24" stroke-width="1" fill="none"/>'
                      % (sx * (31 + i * 0.6), 6 + i * 7.4, HAIR, sx * (28 + i * 0.6), 4 + i * 7.4, sx * 3, sx * 5) for i in range(6))
        tie = '<circle cx="%.1f" cy="44" r="3.4" fill="#FF5FA2"/><path d="M%.1f 46 l %.1f 7 l %.1f -1 Z" fill="%s"/>' % (sx * 34.4, sx * 34.4, sx * -2, sx * 4, HAIR)
        return seg + tie
    front = head('<path d="M-29.4 -1 C -31 -20, -22 -36, 0 -37.6 C 22 -36, 31 -20, 29.4 -1 C 26 -6, 22 -12, 14 -14 C 8 -15.6, 3 -17.6, 0 -21 C -4 -16.6, -12 -14.6, -20 -12.4 C -25 -10, -27.6 -6, -29.4 -1 Z" fill="%s"/>' % HAIR
                 + '<path d="M-6 -36 C -12 -35, -18 -32, -22 -27" stroke="#4A3530" stroke-width="2.6" fill="none" stroke-linecap="round"/>'
                 + braid(-1) + braid(1)
                 + '<rect x="-27" y="-28" width="54" height="5" rx="2.5" fill="#FF5FA2" transform="rotate(-3)"/>')
    return back, front

def shayla(c, shade):
    back = head('<path d="M-38 14 C -42 -14, -30 -44, 0 -46 C 30 -44, 42 -14, 38 14 C 40 34, 34 52, 22 60 L -22 60 C -34 52, -40 34, -38 14 Z" fill="%s"/>' % shade)
    front = head('<path d="M-36.4 6 C -38 -20, -26 -42, 0 -43.4 C 26 -42, 38 -20, 36.4 6 C 36 18, 32 26, 26 31 C 28 20, 29 8, 27.6 -2 C 25.4 -20, 15 -31, 0 -31.6 C -15 -31, -25.4 -20, -27.6 -2 C -29 8, -28 20, -26 31 C -32 26, -36 18, -36.4 6 Z" fill="%s"/>' % c
                 + '<path d="M-26 31 C -18 40, 18 40, 26 31 L 30 44 C 14 54, -14 54, -30 44 Z" fill="%s"/>' % c
                 + '<path d="M-27.6 -2 C -25.4 -20, -15 -31, 0 -31.6 C 15 -31, 25.4 -20, 27.6 -2" fill="none" stroke="%s" stroke-width="2.4"/>' % shade
                 + '<circle cx="26" cy="36" r="2.2" fill="#F2C14E"/>')
    return back, front

def cap_ponytail(cap, brim):
    back = head('<path d="M-30 4 C -33 -20, -24 -38, 0 -40 C 24 -38, 33 -20, 30 4 Z" fill="%s"/>' % HAIR
                + '<path d="M22 -30 C 40 -34, 50 -18, 44 4 C 42 14, 36 22, 32 24 C 38 10, 38 -6, 30 -18 Z" fill="%s"/>' % HAIR)
    front = head('<path d="M-29.4 -1 C -31 -14, -27 -22, -18 -24 C -12 -18, -4 -16, 4 -16 C 14 -16, 22 -20, 26 -24 C 30 -18, 31 -10, 29.4 -1 C 26 -8, 22 -12, 16 -13 C 8 -14, -2 -13, -10 -13 C -20 -12, -26 -8, -29.4 -1 Z" fill="%s"/>' % HAIR
                 + '<path d="M-31 -14 C -31 -34, -18 -44, 0 -44.6 C 18 -44, 31 -34, 31 -14 Z" fill="%s"/>' % cap
                 + '<path d="M-31 -14 C -26 -9, 4 -8, 12 -11 C 22 -12, 34 -16, 44 -12 C 40 -18, 32 -19, 31 -14 Z" fill="%s"/>' % brim
                 + '<circle cx="0" cy="-44" r="2.6" fill="%s"/>' % brim
                 + '<circle cx="31" cy="-22" r="3" fill="#FF5FA2"/>')
    return back, front

def concept(kind):
    shadow = inner('shadow')
    headbase = inner('head_base')
    if kind == 'braids':
        c, sh, trim, shoe = '#E2457F', '#C2346A', '#F6C445', '#FFFFFF'
        hb, hf = braids()
        tunic = dress(c, sh, trim)
        sleeve = c
    elif kind == 'shayla':
        c, sh, trim, shoe = '#17A398', '#118077', '#FFFFFF', '#FF6B57'
        hb, hf = shayla('#D9CBEF', '#B9A6DB')
        tunic = dress(c, sh, trim)
        sleeve = c
    else:
        c, sh, trim, shoe = '#3456B8', '#28428F', '#FFC233', '#FFFFFF'
        hb, hf = cap_ponytail('#FFB020', '#E58A00')
        tunic = (dress(c, sh, trim, length=-30)
                 + '<path d="M-14 -31 L -12.6 -8 L -2 -8 L 0 -26 L 2 -8 L 12.6 -8 L 14 -31 Z" fill="#E7EAF4"/>')
        sleeve = c
    back_arm, front_arm = arms(sleeve)
    g = (shadow + hb + body(shoes(shoe if kind != 'cap' else '#FF6B57') + tunic + (neckline(trim) if kind != 'shayla' else '') + back_arm)
         + headbase + inner('face_default').replace('stroke-width="3"', 'stroke-width="2"')[:-4]
         + '<path d="M-18.2 -0.4 L-20.4 -1.6 M-17 -3.4 L-18.8 -5.2" stroke="#241A20" stroke-width="1.3" stroke-linecap="round"/>'
         + '<path d="M18.2 -0.4 L20.4 -1.6 M17 -3.4 L18.8 -5.2" stroke="#241A20" stroke-width="1.3" stroke-linecap="round"/></g>'
         + hf + body(front_arm))
    return svg(g)

if __name__ == '__main__':
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out'); os.makedirs(out, exist_ok=True)
    for k in ('braids', 'shayla', 'cap'):
        open(os.path.join(out, 'roya_%s.svg' % k), 'w').write(concept(k))
    print('ok')
