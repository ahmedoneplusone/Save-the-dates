"""Harvest-day climbers (update 1.6): two farmers as jointed parts, drawn facing left (towards their palm), so the game
can pose them climbing with the كَرّ: the palm-fibre rope round the trunk and his lower back, with a padded strap where
it presses (cream cloth stitched with red yarn, like the Pitt Rivers Museum's date-palm backstrap 2003.10.73). Each
part turns about its pivot: limbs hang straight down from their joint. Also the nets: a bundle in his hand, the knot
he pulls tight on a bunch, and the rope pieces the game tiles along a line."""
import math, os, sys
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(__file__))
from draw import Part, hexc, bez, cbez, write_entries

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), 'out')

A = dict(  # أبو صالح, the left palm: white thobe, red شماغ wound as a turban, black beard
    thobe='#F3EEE2', thobe_sh='#DCD4C2', thobe_dk='#C4BAA4', belt='#7A4E22', belt_l='#9C6A36',
    sirwal='#D9DCE6', sirwal_sh='#C3C7D4', skin='#C98A62', skin_sh='#AE7350', skin_dk='#8E5A3A',
    hair='#2A1E1E', hair_l='#4A3A36', scarf='#FFFFFF', scarf_sh='#E6DCDC', check='#E8384F', check_dk='#C42A40')
B = dict(  # أبو فهد, the right palm: a sand-coloured thobe, white غترة as a turban, grey beard
    thobe='#E5D2AC', thobe_sh='#CDB890', thobe_dk='#B8A27B', belt='#5A3A1E', belt_l='#7C5530',
    sirwal='#F3EEE2', sirwal_sh='#DCD4C2', skin='#B9784F', skin_sh='#9C613E', skin_dk='#7C4A2E',
    hair='#8F8B87', hair_l='#B5B1AC', scarf='#FBFBFD', scarf_sh='#E2E5EE', check=None, check_dk=None)
ROPE, ROPE_D, ROPE_L, ROPE_DK = hexc('#C99A55'), hexc('#A47638'), hexc('#EAD3A0'), hexc('#7A4E22')


def C(pal, k, a=255):
    return hexc(pal[k], a)


# ---------------------------------------------------------------------------------------------------- head
def head(name, pal, beard):
    p = Part(name, 26, 26, (13.3, 23.4))
    # the turban's tail hangs down his back, behind everything
    tail = p.layer()
    p.poly([(16.4, 9.6), (20.4, 9.8), (22.9, 15.5), (23.6, 23.2), (21.6, 25.6), (19.6, 24.2), (19.2, 17.5), (16.6, 13.6)], C(pal, 'scarf_sh'), tail)
    scarf_pattern(p, pal, tail, shade=True)
    p.comp(tail)
    # neck
    p.capsule((13.3, 23.4), (13.0, 19.5), 2.5, 2.5, C(pal, 'skin_sh'))
    # face, in profile looking left: brow, nose, lips under the moustache, chin, jaw, the back of the head
    face = [(8.4, 9.4)] + cbez((8.4, 9.4), (6.8, 10.0), (6.6, 11.6), (6.4, 12.8))[1:] \
        + cbez((6.4, 12.8), (5.6, 14.0), (4.2, 15.2), (4.6, 16.0))[1:] \
        + cbez((4.6, 16.0), (5.0, 16.6), (5.9, 16.5), (6.2, 16.9))[1:] \
        + cbez((6.2, 16.9), (6.0, 18.2), (6.4, 19.6), (7.2, 20.4))[1:] \
        + cbez((7.2, 20.4), (9.0, 21.8), (12.6, 21.4), (14.6, 19.6))[1:] \
        + cbez((14.6, 19.6), (16.8, 18.0), (18.0, 14.0), (17.4, 10.6))[1:] + [(12.0, 8.6)]
    p.poly(face, C(pal, 'skin'))
    # a little shade under the cheekbone, towards the back of the face
    sh = p.layer()
    p.poly([(12.4, 16.8), (16.2, 15.2), (17.2, 12.0), (17.6, 17.0), (14.8, 20.4), (11.6, 21.0)], C(pal, 'skin_sh'), sh)
    p.paste_masked(sh, Part.mask_of(face_layer(p, face)))
    # ear
    p.ellipse(14.7, 15.0, 1.45, 2.05, C(pal, 'skin_sh'))
    p.ellipse(14.9, 15.1, 0.6, 1.1, C(pal, 'skin_dk'))
    # beard along the jaw, then the moustache
    if beard == 'black':
        p.poly([(13.9, 16.9), (14.4, 19.2), (12.2, 21.2), (9.0, 21.7), (7.0, 20.6), (6.6, 19.2), (8.6, 19.9), (11.2, 19.6), (12.9, 18.0)], C(pal, 'hair'))
        p.line([(8.0, 21.0), (11.6, 20.6)], 0.35, C(pal, 'hair_l'))
    else:  # a full grey beard, a little longer at the chin
        p.poly([(13.8, 15.8), (15.0, 18.8), (13.4, 21.8), (10.4, 23.4), (7.4, 23.0), (6.0, 20.6), (6.2, 18.8), (8.4, 19.2), (11.2, 18.4), (12.8, 16.8)], C(pal, 'hair'))
        p.line([(8.2, 21.4), (10.8, 22.2)], 0.35, C(pal, 'hair_l'))
        p.line([(11.6, 20.2), (13.2, 19.0)], 0.35, C(pal, 'hair_l'))
    p.poly([(5.6, 16.7)] + bez((5.6, 16.7), (8.0, 16.0), (10.4, 16.9))[1:] + [(10.9, 17.7)] + bez((10.9, 17.7), (8.6, 18.9), (6.0, 18.2))[1:] + [(5.2, 17.6)], C(pal, 'hair'))
    # eye and brow
    p.ellipse(8.7, 13.5, 0.72, 0.95, hexc('#2A1E1E'))
    p.circle(8.45, 13.2, 0.24, hexc('#FFFFFF', 220))
    p.line([(7.5, 12.05), (8.9, 11.75), (10.1, 11.95)], 0.62, C(pal, 'hair' if beard == 'black' else 'hair'))
    # nose shading
    p.line([(5.6, 15.6), (6.4, 15.9)], 0.35, C(pal, 'skin_sh'))
    # the turban: a cloth wound round and round, its front low over the brow
    tur = p.layer()
    t = [(5.0, 11.4)] + cbez((5.0, 11.4), (4.4, 7.6), (6.8, 3.6), (11.6, 2.8))[1:] \
        + cbez((11.6, 2.8), (16.0, 2.0), (20.6, 4.0), (20.8, 8.2))[1:] \
        + cbez((20.8, 8.2), (21.0, 10.6), (19.6, 12.4), (17.6, 12.8))[1:] \
        + cbez((17.6, 12.8), (14.6, 12.0), (11.6, 11.0), (8.4, 11.2))[1:] + [(6.0, 11.8)]
    p.poly(t, C(pal, 'scarf'), tur)
    scarf_pattern(p, pal, tur, shade=False)
    # the folds of the winding
    for a, b, c in (((5.4, 9.4), (12.0, 7.4), (20.4, 9.8)), ((6.4, 6.4), (12.6, 4.6), (19.6, 6.0)), ((5.2, 11.0), (12.0, 9.8), (18.6, 11.8))):
        p.line(bez(a, b, c), 0.55, C(pal, 'scarf_sh'), tur)
    # its underside shade where it sits on his head
    p.line(bez((7.6, 11.6), (12.4, 10.6), (17.4, 12.6)), 0.7, C(pal, 'scarf_sh'), tur)
    p.comp(tur)
    # the tucked end, a small knot at the back
    p.ellipse(19.2, 9.6, 1.8, 1.5, C(pal, 'scarf_sh'))
    if pal['check']:
        p.circle(19.2, 9.6, 0.5, C(pal, 'check'))
    return p


def face_layer(p, face):
    l = p.layer()
    p.poly(face, (255, 255, 255, 255), l)
    return l


def scarf_pattern(p, pal, layer, shade):
    """The شماغ's red check, clipped to the cloth; a white غترة stays plain."""
    if not pal['check']:
        return
    pat = p.layer()
    col = C(pal, 'check_dk' if shade else 'check')
    step, w = 1.75, 0.5
    for i in range(-30, 30):
        x = i * step
        p.line([(x, -2), (x + 34 * 0.27, 34)], w, col, pat)            # one way, leaning with the winding
        p.line([(-2, x), (34, x - 34 * 0.18)], w, col, pat)            # and across
    m = Part.mask_of(layer)
    pat_alpha = pat.split()[3]
    from PIL import ImageChops
    keep = ImageChops.multiply(pat_alpha, m)
    s = pat.copy()
    s.putalpha(keep)
    layer.alpha_composite(s)


# ---------------------------------------------------------------------------------------------------- body
def torso(name, pal):
    p = Part(name, 28, 44, (13.0, 36.0))
    # the rolled nets on his back, behind him
    roll = p.layer()
    p.capsule((18.6, 10.6), (22.2, 25.6), 3.3, 3.1, ROPE, roll)
    net = p.layer()
    for i in range(-12, 16):
        x = 12 + i * 1.3
        p.line([(x, 4), (x + 12, 32)], 0.38, ROPE_L, net)
        p.line([(x + 12, 4), (x, 32)], 0.38, ROPE_L, net)
    roll.alpha_composite(masked(net, roll))
    for y in (13.4, 20.4):  # cords tying the roll
        p.line([(17.6, y - 0.4), (23.6, y + 1.6)], 0.7, ROPE_DK, roll)
    p.comp(roll)
    # the thobe from collar to belt: chest in front (left), back behind (right)
    body = [(9.6, 6.4)] + cbez((9.6, 6.4), (7.4, 7.2), (6.4, 10.0), (6.4, 13.4))[1:] \
        + cbez((6.4, 13.4), (6.4, 18.6), (6.6, 24.6), (7.4, 29.6))[1:] + [(19.2, 29.6)] \
        + cbez((19.2, 29.6), (20.2, 23.0), (20.2, 15.0), (19.4, 10.4))[1:] \
        + cbez((19.4, 10.4), (18.6, 7.0), (16.0, 5.6), (13.6, 5.8))[1:] + [(11.4, 6.0)]
    bl = p.layer()
    p.poly(body, C(pal, 'thobe'), bl)
    sh = p.layer()                                                          # shade down his back
    p.poly([(16.2, 6.6), (21.0, 9.6), (21.0, 30.0), (16.6, 30.0), (17.4, 19.0)], C(pal, 'thobe_sh'), sh)
    p.line(bez((9.2, 12.6), (10.2, 20.0), (9.6, 28.4)), 0.55, C(pal, 'thobe_sh'), sh)
    bl.alpha_composite(masked(sh, bl))
    p.comp(bl)
    p.ellipse(12.0, 6.4, 2.8, 1.15, C(pal, 'thobe_sh'))                  # collar
    p.ellipse(11.8, 6.0, 2.3, 0.75, C(pal, 'skin_sh'))
    # the tucked-up skirt below the belt, falling in folds over his thighs
    sk = p.layer()
    skirt = [(7.2, 30.6), (19.4, 30.6)] + cbez((19.4, 30.6), (20.8, 33.0), (21.2, 35.8), (20.6, 38.4))[1:] \
        + [(18.2, 39.2), (16.0, 38.4), (13.6, 39.4), (11.2, 38.4), (8.8, 39.2), (6.6, 38.6)] \
        + cbez((6.6, 38.6), (6.0, 35.8), (6.2, 33.0), (7.2, 30.6))[1:]
    p.poly(skirt, C(pal, 'thobe'), sk)
    for x0, x1 in ((10.2, 9.6), (13.6, 13.8), (17.0, 17.6)):
        p.line([(x0, 32.0), (x1, 38.2)], 0.5, C(pal, 'thobe_sh'), sk)
    p.poly([(17.4, 30.6), (19.4, 30.6), (21.0, 35.8), (20.6, 38.4), (18.2, 39.2)], C(pal, 'thobe_sh'), sk)
    p.comp(sk)
    # the belt that holds the thobe up, knotted in front
    p.poly([(7.2, 28.6), (19.4, 28.6), (19.4, 31.2), (7.2, 31.2)], C(pal, 'belt'))
    p.line([(7.6, 29.4), (19.0, 29.4)], 0.45, C(pal, 'belt_l'))
    p.ellipse(8.4, 29.9, 1.5, 1.3, C(pal, 'belt'))
    p.poly([(7.4, 30.2), (8.6, 30.4), (8.0, 33.0), (6.6, 32.6)], C(pal, 'belt'))
    p.poly([(8.4, 30.4), (9.6, 30.2), (10.0, 32.4), (8.8, 32.7)], C(pal, 'belt_l'))
    # the strap of the roll across his chest
    p.line(bez((15.0, 6.8), (10.6, 15.4), (7.8, 27.8)), 1.05, ROPE_D)
    p.line(bez((14.8, 6.6), (10.4, 15.2), (7.6, 27.6)), 0.48, ROPE)
    return p


def masked(src, by):
    from PIL import ImageChops
    s = src.copy()
    s.putalpha(ImageChops.multiply(src.split()[3], by.split()[3]))
    return s


def upper_arm(name, pal):
    p = Part(name, 8, 21, (4.0, 3.0))
    p.capsule((4.0, 3.0), (4.0, 18.0), 3.2, 2.85, C(pal, 'thobe_sh'))
    p.capsule((3.55, 3.0), (3.65, 17.8), 2.6, 2.25, C(pal, 'thobe'))
    return p


def forearm(name, pal):
    p = Part(name, 8, 23.4, (4.0, 2.6))
    p.capsule((4.0, 2.6), (4.0, 6.4), 2.8, 2.7, C(pal, 'thobe_sh'))
    p.capsule((3.6, 2.6), (3.7, 6.0), 2.3, 2.15, C(pal, 'thobe'))
    p.capsule((4.0, 7.2), (4.0, 16.4), 2.05, 1.7, C(pal, 'skin'))
    p.capsule((4.6, 8.0), (4.4, 15.8), 0.85, 0.65, C(pal, 'skin_sh'))
    p.rrect(4.0 - 2.5, 6.2, 4.0 + 2.5, 7.4, 0.6, C(pal, 'thobe_sh'))          # the rolled-up cuff
    # a fist round the rope: fingers wrapped forward, the thumb over them
    p.rrect(1.5, 16.6, 6.5, 21.6, 2.0, C(pal, 'skin'))
    p.line([(2.1, 18.4), (5.9, 18.4)], 0.35, C(pal, 'skin_sh'))
    p.line([(2.1, 19.9), (5.9, 19.9)], 0.35, C(pal, 'skin_sh'))
    p.capsule((1.8, 17.2), (2.7, 19.8), 0.9, 0.8, C(pal, 'skin_sh'))
    return p


def thigh(name, pal):
    p = Part(name, 10, 25.6, (5.0, 3.0))
    p.capsule((5.0, 3.0), (5.0, 22.2), 3.7, 3.0, C(pal, 'sirwal_sh'))
    p.capsule((4.5, 3.0), (4.6, 22.0), 3.1, 2.45, C(pal, 'sirwal'))
    return p


def shin(name, pal):
    p = Part(name, 8, 24, (4.0, 2.6))
    p.capsule((4.0, 10.0), (4.0, 21.0), 2.1, 1.7, C(pal, 'skin'))
    p.capsule((4.7, 11.0), (4.5, 20.6), 0.8, 0.6, C(pal, 'skin_sh'))
    p.capsule((4.0, 2.6), (4.0, 8.8), 3.2, 2.9, C(pal, 'sirwal_sh'))
    p.capsule((3.6, 2.6), (3.7, 8.6), 2.65, 2.4, C(pal, 'sirwal'))
    p.rrect(4.0 - 2.9, 8.2, 4.0 + 2.9, 10.0, 0.8, C(pal, 'sirwal_sh'))     # the rolled hem
    return p


def foot(name, pal):
    p = Part(name, 14, 8.5, (10.6, 2.4))
    f = [(9.0, 1.2)] + cbez((9.0, 1.2), (6.6, 2.4), (3.6, 3.4), (2.2, 4.4))[1:] \
        + cbez((2.2, 4.4), (0.8, 5.0), (0.8, 6.8), (2.2, 7.0))[1:] + [(11.6, 7.1)] \
        + cbez((11.6, 7.1), (13.2, 7.0), (13.4, 4.4), (12.4, 2.8))[1:] + [(11.2, 1.4)]
    p.poly(f, C(pal, 'skin'))
    p.line([(2.4, 6.6), (11.6, 6.7)], 0.55, C(pal, 'skin_sh'))                  # the sole
    for x in (3.0, 4.2):
        p.line([(x, 4.6), (x + 0.3, 5.6)], 0.3, C(pal, 'skin_sh'))              # toes
    p.ellipse(11.0, 2.6, 0.8, 0.7, C(pal, 'skin_sh'))                            # ankle bone
    return p


# ---------------------------------------------------------------------------------------------------- كَرّ and nets
def karr_pad():
    p = Part('climb_pad', 18, 9, (9.0, 4.5))
    p.rrect(1.2, 1.6, 16.8, 7.4, 2.6, hexc('#D9CBAE'))
    p.rrect(1.4, 1.4, 16.6, 6.6, 2.4, hexc('#F2E9D5'))
    for i in range(7):                                                             # red yarn stitching
        x = 4.2 + i * 1.6
        p.line([(x - 0.5, 3.0), (x + 0.5, 5.0)], 0.36, hexc('#C0313F'))
    for x0 in (1.2, 14.4):                                                          # the rope ends bound round it
        p.rrect(x0, 1.0, x0 + 2.4, 7.8, 1.0, ROPE)
        p.line([(x0 + 0.4, 2.4), (x0 + 2.0, 3.4)], 0.35, ROPE_D)
        p.line([(x0 + 0.4, 4.6), (x0 + 2.0, 5.6)], 0.35, ROPE_D)
    return p


def rope_tile(name, thick, ppu=6):
    """A palm-fibre rope, tiled along a line by the game: twists every 1.5 units, so it repeats every 6."""
    p = Part(name, 6, thick, (3, thick / 2), ppu)
    p.rrect(0, 0.05 * thick, 6, 0.95 * thick, 0, ROPE)
    for i in range(-1, 6):
        x = i * 1.5
        p.poly([(x, 0.95 * thick), (x + 0.55, 0.95 * thick), (x + 0.55 + 0.6 * thick, 0.05 * thick), (x + 0.6 * thick, 0.05 * thick)], ROPE_D)
    p.line([(-1, 0.3 * thick), (7, 0.3 * thick)], max(0.25, 0.16 * thick), hexc('#E3C58B', 200))
    return p


def net_ball():
    p = Part('net_ball', 16, 16, (8, 8))
    from PIL import ImageChops
    ball = p.layer()
    p.ellipse(8.0, 8.4, 6.2, 5.6, ROPE, ball)
    p.ellipse(9.2, 6.4, 3.4, 3.0, hexc('#D6AA66'), ball)
    cords = p.layer()
    for i in range(-8, 10):
        x = i * 1.5
        p.line([(x, 0), (x + 10, 16)], 0.42, ROPE_L, cords)
        p.line([(x + 10, 0), (x, 16)], 0.42, ROPE_L, cords)
    ball.alpha_composite(masked(cords, ball))
    p.comp(ball)
    for a, b in (((4.0, 12.0), (2.2, 14.8)), ((12.4, 12.2), (13.6, 15.0))):     # loose ends
        p.line([a, b], 0.6, ROPE_D)
    p.line(bez((3.0, 7.0), (8.0, 4.0), (13.2, 7.6)), 0.6, ROPE_D)                  # the drawstring round it
    return p


def net_tie():
    p = Part('net_tie', 22, 15, (11.0, 4.4))
    for x in (2.6, 5.6, 8.6, 11.0, 13.4, 16.4, 19.4):                               # the cords gathered up to the knot
        p.line(bez((11.0, 4.6), ((11.0 + x) / 2, 9.0), (x, 14.4)), 0.75, ROPE)
        p.line(bez((11.0, 4.6), ((11.0 + x) / 2 - 0.15, 9.0), (x - 0.15, 14.2)), 0.32, ROPE_L)
    p.capsule((10.2, 5.2), (7.0, 10.4), 0.85, 0.7, ROPE_D)                        # the loose ends of the drawstring
    p.capsule((11.8, 5.2), (14.6, 9.8), 0.85, 0.7, ROPE_D)
    p.ellipse(11.0, 4.4, 2.8, 2.2, ROPE_DK)
    p.ellipse(11.0, 4.1, 2.2, 1.6, ROPE)
    p.line([(9.6, 3.6), (12.4, 4.8)], 0.42, ROPE_D)
    return p


def build(out):
    entries = []
    parts = []
    for tag, pal, beard in (('a', A, 'black'), ('b', B, 'grey')):
        parts += [head('climber_%s_head' % tag, pal, beard), torso('climber_%s_torso' % tag, pal),
                  upper_arm('climber_%s_arm' % tag, pal), forearm('climber_%s_forearm' % tag, pal),
                  thigh('climber_%s_thigh' % tag, pal), shin('climber_%s_shin' % tag, pal), foot('climber_%s_foot' % tag, pal)]
    parts += [karr_pad(), rope_tile('rope', 2.4), rope_tile('cord', 1.1, 8), net_ball(), net_tie()]
    imgs = {}
    for p in parts:
        imgs[p.name] = p.save(os.path.join(out, 'boss'), entries)
    write_entries(os.path.join(out, 'entries.json'), entries)
    return parts, imgs, entries


if __name__ == '__main__':
    parts, imgs, entries = build(OUT)
    # contact sheet with pivots marked
    pad = 16
    W = sum(i.width + pad for i in imgs.values()) + pad
    H = max(i.height for i in imgs.values()) + 2 * pad
    sheet = Image.new('RGBA', (W, H), (200, 225, 240, 255))
    d = ImageDraw.Draw(sheet)
    x = pad
    for p in parts:
        im = imgs[p.name]
        sheet.alpha_composite(im, (x, pad))
        px, py = p.pivot[0] * p.ppu, p.pivot[1] * p.ppu
        d.ellipse([x + px - 3, pad + py - 3, x + px + 3, pad + py + 3], outline=(255, 0, 255, 255), width=2)
        x += im.width + pad
    sheet.save(os.path.join(OUT, 'parts_sheet.png'))
    print(len(entries), 'parts', sheet.size)
