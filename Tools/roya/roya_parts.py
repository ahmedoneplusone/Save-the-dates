"""رؤيا's dress-up set, like حمودي's shop: six jalabiyas, six haircuts, six head pieces, his four glasses, and outfits.
Every part is a layer on the same canvas as his parts (viewBox 139 245 192 320), so the game composes them the same way."""
import math, os
from concepts import inner, svg, head, body, SKIN
from concepts3 import (HAIR, HAIR_D, HAIR_L, GOLD, GOLD_D, GOLD_L, braid, hair_back, hair_front, face_girl, gown, hem,
                       neck_embroidery, arms, legs_shoes, shayla, bukhnaq, garangao_cap, palm)

# ---------------------------------------------------------------- jalabiyas (the thobe shelf)

def flower(x, y, r, petal, centre='#F2C14E'):
    g = ''.join('<circle cx="%.2f" cy="%.2f" r="%.2f" fill="%s"/>' % (x + r * math.cos(a), y + r * math.sin(a), r * 0.72, petal)
                for a in [i * 2 * math.pi / 5 - math.pi / 2 for i in range(5)])
    return g + '<circle cx="%.2f" cy="%.2f" r="%.2f" fill="%s"/>' % (x, y, r * 0.6, centre)

def dress_pink():
    c, sh = '#E2457F', '#C2346A'
    t = gown(c, sh) + hem(GOLD) + neck_embroidery(GOLD, '#FFFFFF')
    t += ''.join('<circle cx="%s" cy="-19" r="1.6" fill="%s"/>' % (x, GOLD) for x in range(-20, 21, 5))
    return t, c, sh, GOLD, '#FFFFFF'

def dress_purple():
    c, sh = '#6A3FB5', '#55309A'
    t = gown(c, sh) + hem(GOLD) + neck_embroidery(GOLD, '#E2457F')
    t += '<rect x="-4.2" y="-58" width="8.4" height="44" rx="2" fill="#E2457F"/>'
    t += ''.join('<path d="M0 %s l 2.4 2.8 l -2.4 2.8 l -2.4 -2.8 Z" fill="%s"/>' % (y, GOLD) for y in range(-56, -18, 6))
    return t, c, sh, '#E2457F', GOLD

def dress_teal():
    c, sh = '#17A398', '#118077'
    t = gown(c, sh) + hem('#FFFFFF') + neck_embroidery('#FFFFFF', '#FFD166')
    t += ''.join(flower(x, -20, 1.7, '#FFFFFF') for x in (-17, -6, 6, 17))
    t += ''.join('<path d="M%s -20 q 2.6 -2 5.2 0" stroke="#7FE0C2" stroke-width="1.1" fill="none"/>' % (x + 2.4) for x in (-17, -6, 6))
    return t, c, sh, '#FFFFFF', '#FFD166'

def dress_yellow():
    c, sh = '#FFC93C', '#EFAE1F'
    t = gown(c, sh) + neck_embroidery('#E8603C', '#E8603C')
    zig = 'M-25 -18 ' + ' '.join('L %s %s' % (x, -18 + (3 if i % 2 == 0 else 0)) for i, x in enumerate(range(-22, 27, 3)))
    t += '<path d="%s" stroke="#E8603C" stroke-width="1.8" fill="none" stroke-linejoin="round"/>' % zig + hem('#E8603C', w=2.2)
    t += '<path d="M-14 -50 C -12 -44, -12 -38, -14 -32 M14 -50 C 12 -44, 12 -38, 14 -32" stroke="#E8603C" stroke-width="1.4" fill="none" stroke-dasharray="2 2"/>'
    return t, c, sh, '#E8603C', '#E8603C'

def dress_sadu():
    c, sh = '#F4E6CC', '#E2CFAE'
    t = gown(c, sh)
    t += '<rect x="-5.4" y="-62" width="10.8" height="47" fill="#FFFFFF"/><path d="M-5.4 -62 V -15 M5.4 -62 V -15" stroke="#22202A" stroke-width="1"/>'
    t += ''.join('<path d="M-4 %s l 4 -2.6 l 4 2.6 l -4 2.6 Z" fill="%s"/>' % (y, '#B3262E' if i % 2 else '#22202A') for i, y in enumerate(range(-58, -17, 5)))
    t += '<path d="M-25.6 -17 Q 0 -15.4 25.6 -17 L 26 -12 Q 0 -10.4 -26 -12 Z" fill="#B3262E"/>'
    t += ''.join('<path d="M%s -16 l 2.4 1.8 l -2.4 1.8 l -2.4 -1.8 Z" fill="#F4E6CC"/>' % x for x in range(-21, 24, 6))
    return t, c, sh, '#B3262E', '#B3262E'

def dress_green():
    c, sh = '#1C8C4E', '#15723F'
    t = gown(c, sh) + hem('#FFFFFF') + hem(GOLD, w=1.4, y=-0.6) + neck_embroidery('#FFFFFF')
    t += palm(-11, -18, '#FFFFFF', 0.95) + palm(11, -18, '#FFFFFF', 0.95)
    return t, c, sh, '#FFFFFF', '#FFFFFF'

DRESSES = [('dress_pink', 'وردي', 0, dress_pink), ('dress_purple', 'بنفسجي', 400, dress_purple),
           ('dress_teal', 'فيروزي', 400, dress_teal), ('dress_yellow', 'ليموني', 400, dress_yellow),
           ('dress_sadu', 'سدو', 500, dress_sadu), ('dress_green', 'أخضر', 500, dress_green)]

# ---------------------------------------------------------------- haircuts (back layer, front layer)

def hair_braids(tie='#FFC233'):
    return head(hair_back()), head(hair_front() + braid(-1, tie) + braid(1, tie))

def hair_ponytail(tie='#FF5FA2'):
    """ذيل حصان: tied high at the back of the crown, swinging out to one side."""
    tail = ('<path d="M-8 -38 C -30 -48, -50 -34, -48 -10 C -47 6, -42 22, -34 34 C -37 20, -38 6, -35 -6 C -32 -18, -24 -28, -10 -30 Z" fill="%s" stroke="%s" stroke-width="0.9"/>' % (HAIR, HAIR_D)
            + '<path d="M-18 -38 C -34 -42, -44 -28, -43 -8" stroke="%s" stroke-width="2.2" fill="none" stroke-linecap="round" opacity="0.85"/>' % HAIR_L
            + '<path d="M-22 -31 C -34 -30, -40 -14, -39 6" stroke="%s" stroke-width="0.9" fill="none" opacity="0.8"/>' % HAIR_D
            + '<path d="M-34 34 q -1 -7 1 -13 M-34 34 q -3.4 -5 -4.4 -12" stroke="%s" stroke-width="1.1" fill="none"/>' % HAIR)
    # the whole tail inside the canvas: drawn as it was, its outer curve ran past the left edge and was cut straight
    tail = '<g transform="translate(-8 0) scale(0.8 1) translate(8 0)">%s</g>' % tail
    scr = ('<ellipse cx="-10" cy="-35" rx="4.6" ry="6.2" transform="rotate(30 -10 -35)" fill="%s"/>' % tie
           + '<path d="M-12.4 -39.6 q 2.4 3.6 0.6 8.4" stroke="#00000030" stroke-width="0.8" fill="none"/>')
    back = head(hair_back())
    front = head(tail + hair_front() + scr)
    return back, front

def hair_bun(tie='#FF5FA2'):
    """كعكة: a round bun on top with a twist line and a band."""
    bun = ('<circle cx="0" cy="-44" r="11.4" fill="%s" stroke="%s" stroke-width="0.9"/>' % (HAIR, HAIR_D)
           + '<path d="M-7 -48 C -2 -54, 6 -52, 7 -46 C 8 -40, 0 -36, -5 -40" stroke="%s" stroke-width="1.6" fill="none" stroke-linecap="round" opacity="0.85"/>' % HAIR_L
           + '<path d="M-10.4 -36.4 Q 0 -32 10.4 -36.4" stroke="%s" stroke-width="3" fill="none" stroke-linecap="round"/>' % tie)
    return head(bun + hair_back()), head(hair_front())

def hair_long():
    """مفتوح: long and loose, falling over the shoulders on both sides."""
    side = ''
    for s in (-1, 1):
        side += ('<path d="M%s -16 C %s -4, %s 12, %s 30 C %s 40, %s 48, %s 54 C %s 44, %s 30, %s 16 C %s 4, %s -6, %s -14 Z" fill="%s"/>'
                 % (s * 22, s * 34, s * 37, s * 36, s * 35, s * 32, s * 28, s * 27.6, s * 26.6, s * 26, s * 25.6, s * 24, s * 18, HAIR)
                 + '<path d="M%s -6 C %s 8, %s 26, %s 44" stroke="%s" stroke-width="1.6" fill="none" stroke-linecap="round" opacity="0.8"/>' % (s * 30, s * 33, s * 33.4, s * 31, HAIR_L)
                 + '<path d="M%s 4 C %s 18, %s 32, %s 48" stroke="%s" stroke-width="0.9" fill="none" opacity="0.8"/>' % (s * 28, s * 30, s * 30.4, s * 29.4, HAIR_D)
                 + '<path d="M%s 54 l %s -5 M%s 53 l %s -6" stroke="%s" stroke-width="1.2" stroke-linecap="round"/>' % (s * 28, s * -1.2, s * 31, s * 0.6, HAIR))
    return head(hair_back(long=True)), head(hair_front() + side)

def hair_side_braid(tie='#FF5FA2'):
    """ضفيرة جنب: all her hair in one braid over the right shoulder, a short lock on the other side."""
    lock = ('<path d="M-24 -14 C -35 -6, -37 4, -34.4 14 L -25.4 16 C -25.6 6, -24.4 -4, -20 -12 Z" fill="%s"/>' % HAIR
            + '<path d="M-28 -8 C -31 0, -31.4 6, -31 12" stroke="%s" stroke-width="1.4" fill="none" stroke-linecap="round" opacity="0.8"/>' % HAIR_L)
    return head(hair_back()), head(hair_front() + lock + braid(1, tie, length=1.18, lobes=9))

def hair_curly():
    """كيرلي: a short curly bob, a ring of curls round the face."""
    back = '<path d="M-31 4 C -34 -20, -24 -39, 0 -41 C 24 -39, 34 -20, 31 4 C 33 14, 30 22, 24 24 L -24 24 C -30 22, -33 14, -31 4 Z" fill="%s"/>' % HAIR
    back += ''.join('<circle cx="%.1f" cy="%.1f" r="5.2" fill="%s"/>' % (x, y, HAIR) for x, y in [(-32, 2), (-33, 12), (-28, 21), (32, 2), (33, 12), (28, 21), (-20, 24), (20, 24)])
    front = '<path d="M-29.6 -1 C -31.4 -21, -21 -37.4, 0 -38.4 C 21 -37.4, 31.4 -21, 29.6 -1 C 26 -10, 20 -15, 12 -17 C 4 -19, -4 -19, -12 -17 C -20 -15, -26 -10, -29.6 -1 Z" fill="%s"/>' % HAIR
    curls = [(-24, -18), (-16, -23), (-7, -25), (2, -25.6), (11, -24), (19, -21), (25.6, -15), (-28.6, -9), (29.4, -6), (-31, 2), (31, 4)]
    for x, y in curls:
        front += '<circle cx="%.1f" cy="%.1f" r="5" fill="%s"/>' % (x, y, HAIR)
        front += '<path d="M%.1f %.1f a 2.6 2.6 0 1 1 2.6 2.6" stroke="%s" stroke-width="1.1" fill="none" stroke-linecap="round" opacity="0.85"/>' % (x - 2, y - 0.6, HAIR_L)
    return head(back), head(front)

HAIRS = [('hair_braids', 'ضفيرتين', 0, hair_braids), ('hair_ponytail', 'ذيل حصان', 200, hair_ponytail),
         ('hair_bun', 'كعكة', 200, hair_bun), ('hair_long', 'مفتوح', 250, hair_long),
         ('hair_side_braid', 'ضفيرة جنب', 250, hair_side_braid), ('hair_curly', 'كيرلي', 300, hair_curly)]

# ---------------------------------------------------------------- head pieces (back layer, front layer, does the hair show?)

def head_none(_): return '', '', True

def head_band(_):
    """طوق: a pink band with a bow on one side."""
    g = ('<path d="M-28 -20 C -18 -34, 18 -34, 28 -20" stroke="#FF5FA2" stroke-width="3.8" fill="none" stroke-linecap="round"/>'
         + '<path d="M-25 -24 C -16 -32.6, 16 -32.6, 25 -24" stroke="#FFFFFF" stroke-width="0.9" fill="none" opacity="0.5"/>'
         + '<g transform="translate(19 -29) rotate(24)"><path d="M0 0 C -6 -6, -10 -2, -9 2 C -8 6, -3 4, 0 0 Z M0 0 C 6 -6, 10 -2, 9 2 C 8 6, 3 4, 0 0 Z" fill="#FF5FA2" stroke="#E0397F" stroke-width="0.8"/>'
         + '<circle r="2" fill="#E0397F"/><path d="M-1 1 l -2.4 6 M1 1 l 2.4 6" stroke="#FF5FA2" stroke-width="1.8" stroke-linecap="round"/></g>')
    return '', head(g), True

def head_flowers(_):
    """ورد: two little jasmine-and-rose clips by the parting."""
    g = flower(-18, -27, 2.6, '#FFFFFF', '#F2C14E') + flower(-10.6, -31.6, 2, '#FF8FB8', '#FFFFFF')
    g += '<path d="M-21.6 -22 q -2 -2 -4.4 -1.4 q 1.6 2.6 4.4 1.4 Z" fill="#3DBE6C"/>'
    return '', head(g), True

def head_garangao(_):
    return '', head(garangao_cap()), True

def head_shayla(_):
    b, f = shayla('#F7B6CF', '#E792B4', edge='#FFFFFF', pin=GOLD)
    return b, f, False

def head_shayla_white(_):
    b, f = shayla('#FFFFFF', '#DCE4DE', edge='#1C8C4E', pin=GOLD)
    return b, f, False

def head_bukhnaq(_):
    b, f = bukhnaq()
    return b, f, False

HEADS = [('head_none', 'بدون', 0, head_none), ('head_band', 'طوق', 0, head_band), ('head_flowers', 'ورد', 250, head_flowers),
         ('head_garangao', 'طاقية القرقيعان', 500, head_garangao), ('head_shayla', 'شيلة وردية', 500, head_shayla), ('head_shayla_white', 'شيلة بيضاء', 500, head_shayla_white),
         ('head_bukhnaq', 'بخنق', 800, head_bukhnaq)]

GLASSES = [('glasses_none', 'بدون'), ('glasses_round', 'مدوّرة'), ('glasses_sun', 'شمسية'), ('glasses_colour', 'ملوّنة'), ('glasses_stars', 'نجوم')]

# her outfits, like his (the shop's ready sets)
OUTFITS = [('school', 'يوم المدرسة', 'dress_teal', 'head_band', 'glasses_round', 'hair_ponytail'),
           ('eid', 'العيد', 'dress_pink', 'head_flowers', 'glasses_none', 'hair_long'),
           ('garangao', 'القرقيعان', 'dress_purple', 'head_garangao', 'glasses_none', 'hair_braids'),
           ('kashta', 'الكشتة', 'dress_sadu', 'head_none', 'glasses_sun', 'hair_side_braid'),
           ('captain', 'كابتن الحارة', 'dress_yellow', 'head_none', 'glasses_colour', 'hair_bun'),
           ('national', 'اليوم الوطني', 'dress_green', 'head_shayla_white', 'glasses_none', 'hair_braids')]

def find(lst, key): return next(x for x in lst if x[0] == key)

def compose(dress='dress_pink', hair='hair_braids', headp='head_band', glasses='glasses_none'):
    t, c, sh, cuff, _ = find(DRESSES, dress)[3]()
    hb, hf, shows = find(HEADS, headp)[3](None)
    hair_b, hair_f = find(HAIRS, hair)[3]() if shows else ('', '')
    ba, fa = arms(c, cuff=cuff)
    gl = inner(glasses) if glasses != 'glasses_none' else ''
    g = (inner('shadow') + hb + hair_b + body(legs_shoes(sh, '#FFFFFF') + t + ba) + inner('head_base') + face_girl() + gl
         + hair_f + hf + body(fa))
    return svg(g)

if __name__ == '__main__':
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out', 'parts'); os.makedirs(out, exist_ok=True)
    tiles = []
    for k, n, price, _ in DRESSES: tiles.append(('dress', k, n, price, compose(dress=k)))
    for k, n, price, _ in HAIRS: tiles.append(('hair', k, n, price, compose(hair=k, headp='head_none')))
    for k, n, price, _ in HEADS: tiles.append(('head', k, n, price, compose(headp=k)))
    for k, n in GLASSES[1:]: tiles.append(('glasses', k, n, 0, compose(glasses=k)))
    for k, n, d, h, g, hr in OUTFITS: tiles.append(('outfit', k, n, 0, compose(d, hr, h, g)))
    import json
    for i, (cat, k, n, price, s) in enumerate(tiles):
        open(os.path.join(out, '%s_%s.svg' % (cat, k)), 'w').write(s)
    json.dump([(cat, k, n, price) for cat, k, n, price, _ in tiles], open(os.path.join(out, 'tiles.json'), 'w'), ensure_ascii=False)
    print(len(tiles), 'tiles')
