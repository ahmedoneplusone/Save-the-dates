# The eating loader's close-up (update 1.2): the teen from the chest up takes a date from a خوص basket and eats it.
# Standard library only and drawn with kit.py's palette and shapes, so it matches the dress-up layers it plays with
# (the body, the scarf and every head layer come from shop/parts; this file adds what the close-up needs):
#   loader/face_<expr>   his eating faces, around the point between his eyes (H)
#   loader/arm_upper_<thobe>, loader/arm_fore_<thobe>   the front arm in two bones, each pointing down from its joint
#   loader/hand_open, loader/hand_pinch   the hand, pointing down from the wrist
#   loader/date   one date, centred
#   loader/basket_back, loader/basket_front   the basket in two layers so the hand can dip in between
# python bust.py OUT_DIR writes the SVGs and specs.json (size and pivot of each, pixels from the bottom left).
import json, math, os, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import (SK, SKS, SKD, HAIR, INK, BLUSH, MOUTH, TONGUE, THOBES, DEFS, f, limb, lerp, eyes, brows, svg_doc)

UPPER, FORE = 96.0, 86.0          # bone lengths in concept units (the kit's arms: shoulder to elbow, elbow to wrist)
FACE_BOX = (-96, -50, 192, 150)   # x, y, w, h around H
FACE_PX = 2.0                     # px a unit
BONE_PX = 2.4
DATE_PX = 5.0
BASKET_PX = 2.0

# ---------------------------------------------------------------------------------------------------- faces
def nose():
    return f'<path d="M-7 25 Q0 31 7 25" fill="none" stroke="{SKD}" stroke-width="3.2" stroke-linecap="round"/>'

def blush(op=0.35, rx=11, ry=6):
    return (f'<ellipse cx="-44" cy="31" rx="{rx}" ry="{ry}" fill="{BLUSH}" opacity="{op}"/>'
            f'<ellipse cx="44" cy="31" rx="{rx}" ry="{ry}" fill="{BLUSH}" opacity="{op}"/>')

def cross_eyes():
    """Wide eyes, both looking down at the date right under his nose."""
    return ('<ellipse cx="-28" cy="0" rx="15" ry="16" fill="#FFFFFF"/><ellipse cx="28" cy="0" rx="15" ry="16" fill="#FFFFFF"/>'
            f'<circle cx="-22" cy="7" r="6.5" fill="{HAIR}"/><circle cx="22" cy="7" r="6.5" fill="{HAIR}"/>'
            '<circle cx="-20" cy="4" r="2.2" fill="#FFFFFF"/><circle cx="24" cy="4" r="2.2" fill="#FFFFFF"/>')

def mouth_soft():
    return f'<path d="M-13 50 Q1 57 15 49" fill="none" stroke="{INK}" stroke-width="4.5" stroke-linecap="round"/>'

def mouth_lick():
    """A smile with the tip of his tongue out at one corner: here it comes."""
    return (f'<path d="M12 49 Q22 46 25 53 Q24 62 16 60 Q11 56 12 49 Z" fill="{TONGUE}"/>'
            '<path d="M18 51 Q20 55 19 58" fill="none" stroke="#E0637A" stroke-width="1.6" stroke-linecap="round"/>'
            f'<path d="M-19 46 Q0 60 21 47" fill="none" stroke="{INK}" stroke-width="4.5" stroke-linecap="round"/>')

def mouth_aah():
    return (f'<path d="M-22 40 Q0 32 22 40 Q28 66 13 80 Q0 87 -13 80 Q-28 66 -22 40 Z" fill="{MOUTH}"/>'
            '<ellipse cx="0" cy="59" rx="10" ry="8" fill="#55121F" opacity="0.7"/>'
            '<path d="M-18 41 Q0 35 18 41 L17 47 Q0 42 -17 47 Z" fill="#FFFFFF"/>'
            f'<ellipse cx="0" cy="74" rx="12.5" ry="7" fill="{TONGUE}"/>')

def mouth_chew(s):
    """Lips shut on a mouthful, one cheek puffed out (s = 1: the viewer's right)."""
    return (f'<ellipse cx="{52 * s}" cy="47" rx="21" ry="17" fill="{SK}"/>'
            f'<path d="M{f(40 * s)} 62 Q{f(66 * s)} 62 {f(72 * s)} 44" fill="none" stroke="{SKS}" stroke-width="3" stroke-linecap="round" opacity="0.7"/>'
            f'<ellipse cx="{50 * s}" cy="39" rx="10" ry="6" fill="{BLUSH}" opacity="0.5"/>'
            f'<path d="M{f(-15 * s)} 53 Q{f(-6 * s)} 47 {f(2 * s)} 52 Q{f(9 * s)} 57 {f(17 * s)} 50" fill="none" stroke="{INK}" stroke-width="4.5" stroke-linecap="round"/>'
            f'<circle cx="{f(-17 * s)}" cy="58" r="2.6" fill="#8E3517"/>')

def mouth_yum():
    return (f'<path d="M-23 43 Q0 51 23 43 Q16 66 0 67 Q-16 66 -23 43 Z" fill="{MOUTH}"/>'
            '<path d="M-18 45 Q0 51 18 45 L17 50 Q0 55 -17 50 Z" fill="#FFFFFF"/>'
            f'<ellipse cx="0" cy="60" rx="9" ry="5" fill="{TONGUE}"/>')

def eating_face(kind):
    if kind == "smirk":     # his everyday face, as the dress-up face_default
        return blush() + eyes("cool") + brows("smirk") + nose() + (
            f'<path d="M-17 49 Q3 58 23 43" fill="none" stroke="{INK}" stroke-width="4.5" stroke-linecap="round"/>'
            f'<path d="M25 40 q4 3 2 8" fill="none" stroke="{SKD}" stroke-width="2.4" stroke-linecap="round"/>')
    if kind == "look":      # eyeing the basket, down at his left
        return blush() + eyes("cool", (6, 5)) + brows("cool") + nose() + mouth_soft()
    if kind == "eager":     # the date on its way up
        return blush(0.45) + eyes("wide", (5, 3)) + brows("wide") + nose() + mouth_lick()
    if kind == "aah":
        return blush(0.45) + cross_eyes() + brows("wide") + nose() + mouth_aah()
    if kind in ("chew1", "chew2"):
        return blush() + eyes("cool", (0, -1)) + brows("happy") + nose() + mouth_chew(1 if kind == "chew1" else -1)
    if kind == "yum":
        return blush(0.62, 13, 7) + eyes("happy") + brows("happy") + nose() + mouth_yum()
    raise ValueError(kind)

FACES = ["smirk", "look", "eager", "aah", "chew1", "chew2", "yum"]

# ---------------------------------------------------------------------------------------------------- the arm
def arm_upper(col):
    """Shoulder (0, 0) to elbow (0, UPPER): the thobe's sleeve."""
    c, cs, cd = THOBES[col]
    return limb([(0, 0), (0, UPPER)], 36, c)

def arm_fore(col):
    """Elbow (0, 0) to wrist (0, FORE): the sleeve rolled to the middle of the forearm, as the kit's arms."""
    c, cs, _ = THOBES[col]
    el, wr = (0, 0), (0, FORE)
    cuff = lerp(el, wr, 0.42)
    return (limb([el, wr], 26, SK) + limb([el, cuff], 36, c) + limb([lerp(el, cuff, 0.6), cuff], 39, cs, "butt")
            + limb([lerp(el, cuff, 0.6), lerp(el, cuff, 0.86)], 39, c, "butt"))

def hand_open():
    """Wrist at (0, 0), the hand pointing down: a relaxed open hand, thumb on the left."""
    return (f'<ellipse cx="0" cy="12" rx="14.5" ry="16" fill="{SK}"/>'
            f'<ellipse cx="2" cy="26" rx="12" ry="7.5" fill="{SK}"/>'
            f'<path d="M-4 30 L-4 24 M3 31 L3 25 M9 29 L9 24" stroke="{SKS}" stroke-width="2" stroke-linecap="round"/>'
            f'<ellipse cx="-13" cy="12" rx="5" ry="10.5" fill="{SK}" transform="rotate(18 -13 12)"/>')

PINCH = (0.0, 44.0)   # where the held date's centre sits in the hand's frame

def hand_pinch():
    """Wrist at (0, 0), pointing down: thumb and first finger pinched on a date (the date is its own image, behind)."""
    return (f'<ellipse cx="1" cy="11" rx="14" ry="14" fill="{SK}"/>'
            f'<ellipse cx="5" cy="21" rx="10.5" ry="8" fill="{SK}"/>'
            f'<path d="M-2 24 Q5 28 13 22" fill="none" stroke="{SKS}" stroke-width="2" stroke-linecap="round"/>'
            + limb([(8, 18), (7, 29), (3, 35.5)], 8.5, SK)
            + limb([(-11, 8), (-9, 24), (-3, 35)], 9, SK)
            + f'<path d="M-9 14 Q-11 22 -8 28" fill="none" stroke="{SKS}" stroke-width="1.8" stroke-linecap="round" opacity="0.8"/>')

# ---------------------------------------------------------------------------------------------------- dates
DATE_TONES = [  # base, shade, light
    ("#8E3517", "#5E1E0B", "#C76A35"),      # khalas-ish amber brown
    ("#A2481C", "#6E2A0E", "#DA8A4C"),      # sukkari, lighter
    ("#6E2412", "#46140A", "#A9502A"),      # dark
]

def date(rx=8.5, ry=12.5, tone=0, gloss=True):
    """One date, long way up, centred."""
    b, d, l = DATE_TONES[tone]
    s = (f'<ellipse cx="0" cy="0" rx="{f(rx)}" ry="{f(ry)}" fill="{b}"/>'
         f'<path d="M{f(rx * 0.15)} {f(-ry)} C{f(rx * 1.25)} {f(-ry * 0.55)} {f(rx * 1.2)} {f(ry * 0.65)} {f(rx * 0.1)} {f(ry)} '
         f'C{f(rx * 0.85)} {f(ry * 0.45)} {f(rx * 0.85)} {f(-ry * 0.45)} {f(rx * 0.15)} {f(-ry)} Z" fill="{d}" opacity="0.6"/>'
         f'<path d="M{f(-rx * 0.5)} {f(-ry * 0.1)} q{f(rx * 0.35)} {f(ry * 0.25)} {f(rx * 0.2)} {f(ry * 0.62)} '
         f'M{f(rx * 0.25)} {f(-ry * 0.55)} q{f(-rx * 0.2)} {f(ry * 0.3)} {f(rx * 0.05)} {f(ry * 0.55)}" fill="none" stroke="{d}" stroke-width="{f(max(0.8, rx * 0.13))}" stroke-linecap="round" opacity="0.75"/>')
    if gloss:
        s += (f'<ellipse cx="{f(-rx * 0.38)}" cy="{f(-ry * 0.36)}" rx="{f(rx * 0.26)}" ry="{f(ry * 0.24)}" fill="{l}"/>'
              f'<ellipse cx="{f(-rx * 0.42)}" cy="{f(-ry * 0.42)}" rx="{f(rx * 0.12)}" ry="{f(ry * 0.12)}" fill="#FFFFFF" opacity="0.75"/>')
    s += f'<ellipse cx="0" cy="{f(-ry + 1.4)}" rx="{f(rx * 0.42)}" ry="{f(max(1.2, ry * 0.15))}" fill="#E6C07A"/>'
    return s

def placed(x, y, rot, sc, inner):
    return f'<g transform="translate({f(x)} {f(y)}) rotate({f(rot)}) scale({sc})">{inner}</g>'

# ---------------------------------------------------------------------------------------------------- the basket
RX, RY = 98.0, 24.0          # the rim, around its centre (0, 0)
STRAW, STRAW2, STRAWD = "#E4BA68", "#CFA052", "#AD7F38"
RIM, RIMH, RIMD = "#C99449", "#EBC57F", "#9A6A2C"

def _ellipse_pt(a, rx=RX, ry=RY):
    return rx * math.cos(a), ry * math.sin(a)

def rim(front):
    """Half the braided rim: the front half (y >= 0) or the back half."""
    a0, a1 = (0.0, math.pi) if front else (math.pi, 2 * math.pi)
    x0, y0 = _ellipse_pt(a0)
    x1, y1 = _ellipse_pt(a1)
    sweep = 1
    arc = f"M{f(x0)} {f(y0)} A{f(RX)} {f(RY)} 0 0 {sweep} {f(x1)} {f(y1)}"
    s = (f'<path d="{arc}" fill="none" stroke="{RIM}" stroke-width="15" stroke-linecap="round"/>'
         f'<path d="{arc}" fill="none" stroke="{RIMH}" stroke-width="5" stroke-linecap="round" transform="translate(0 -3)" opacity="0.9"/>')
    ticks = []
    n = 16
    for i in range(n + 1):
        a = a0 + (a1 - a0) * i / n
        x, y = _ellipse_pt(a)
        ticks.append(f"M{f(x - 3)} {f(y - 6)} L{f(x + 3)} {f(y + 6)}")
    s += f'<path d="{" ".join(ticks)}" stroke="{RIMD}" stroke-width="2.2" stroke-linecap="round" opacity="0.8"/>'
    return s

WALL = (f"M{-RX} 0 C{-RX} 40 {-RX + 6} 92 {-RX + 16} 128 L{RX - 16} 128 C{RX - 6} 92 {RX} 40 {RX} 0 "
        f"A{RX} {RY} 0 0 1 {-RX} 0 Z")

def wall():
    cid = "basketWall"
    s = f'<clipPath id="{cid}"><path d="{WALL}"/></clipPath><path d="{WALL}" fill="{STRAW}"/><g clip-path="url(#{cid})">'
    bands = [(STRAW2, STRAWD), ("#D1473E", "#A1302A"), (STRAW, STRAWD), ("#3E9A60", "#2B7447"), (STRAW2, STRAWD), (STRAW, STRAWD)]
    y = 4.0
    for i, (fill, tick) in enumerate(bands):
        h = 12.0 if i in (1, 3) else 15.0
        rx_top = RX - y * 0.12
        rx_bot = RX - (y + h) * 0.12
        top = f"M{f(-rx_top - 4)} {f(y)} Q0 {f(y + 2 * RY)} {f(rx_top + 4)} {f(y)}"
        s += (f'<path d="{top} L{f(rx_bot + 4)} {f(y + h)} Q0 {f(y + h + 2 * RY)} {f(-rx_bot - 4)} {f(y + h)} Z" fill="{fill}"/>')
        # the weave: short slanted stitches, the slant flipping row by row
        k = 1 if i % 2 == 0 else -1
        st = []
        x = -RX
        while x <= RX:
            t = x / RX
            yc = y + RY * (1 - t * t) * 0.98 + h * 0.5
            st.append(f"M{f(x - 3 * k)} {f(yc - h * 0.32)} L{f(x + 3 * k)} {f(yc + h * 0.32)}")
            x += 9
        s += f'<path d="{" ".join(st)}" stroke="{tick}" stroke-width="2.4" stroke-linecap="round" opacity="0.75"/>'
        y += h + 2.5
    # shade on the right where it curves away, and the shadow under the rim (inside the wall's clip)
    s += (f'<path d="M{RX - 26} 0 C{RX - 8} 30 {RX - 2} 80 {RX - 14} 140 L{RX + 20} 140 L{RX + 20} 0 Z" fill="#8A5A22" opacity="0.2"/>'
          f'<path d="M{-RX - 4} 0 A{RX + 4} {RY} 0 0 0 {RX + 4} 0 L{RX + 4} 9 A{RX + 4} {RY + 2} 0 0 1 {-RX - 4} 9 Z" fill="#7A4E1E" opacity="0.25"/>')
    s += '</g>'
    return s

PILE_BACK = [   # x, y, rotation, scale, tone  (drawn back to front)
    (-36, -36, 70, 1.0, 1), (-6, -40, 105, 1.0, 0), (24, -37, 80, 1.0, 2), (50, -30, 115, 1.0, 1),
    (-62, -24, 95, 1.0, 0), (-38, -26, 20, 1.0, 2), (-12, -28, 75, 1.0, 1), (12, -27, 160, 1.0, 0), (38, -24, 100, 1.0, 2), (64, -18, 70, 1.0, 0),
    (-78, -12, 80, 1.0, 1), (-54, -12, 120, 1.0, 2), (-28, -14, 60, 1.0, 0), (-2, -15, 95, 1.0, 1), (24, -14, 30, 1.0, 2), (50, -12, 85, 1.0, 1), (76, -8, 110, 1.0, 0),
    (-66, 0, 100, 1.0, 0), (-40, -2, 75, 1.0, 1), (-14, -3, 115, 1.0, 2), (12, -2, 70, 1.0, 0), (38, -1, 105, 1.0, 1), (62, 2, 80, 1.0, 2),
]
PILE_FRONT = [  # the row along the front rim, in front of the hand when it dips in
    (-56, 10, 85, 1.0, 1), (-28, 12, 110, 1.0, 0), (2, 13, 75, 1.0, 2), (30, 12, 100, 1.0, 1), (58, 9, 70, 1.0, 0),
]

def basket_back():
    s = f'<ellipse cx="0" cy="0" rx="{RX - 6}" ry="{RY - 5}" fill="#5A3818"/>'
    s += f'<ellipse cx="0" cy="-3" rx="{RX - 12}" ry="{RY - 9}" fill="#3F250F"/>'
    s += rim(False)
    for x, y, r, sc, tone in PILE_BACK:
        s += placed(x, y, r, sc, date(tone=tone))
    return s

def basket_front():
    s = wall() + rim(True)
    for x, y, r, sc, tone in PILE_FRONT:
        s += placed(x, y, r, sc, date(tone=tone))
    return s

BASKET_BOX = (-112, -56, 224, 190)   # x, y, w, h around the rim centre

# ---------------------------------------------------------------------------------------------------- output
def box_doc(inner, box, k):
    x, y, w, h = box
    return svg_doc(inner, f"{f(x)} {f(y)} {f(w)} {f(h)}", round(w * k), round(h * k))

def pivot_px(box, k, px=0.0, py=0.0):
    """The pixel of the point (px, py) in the image of box, counted from the bottom left (the manifest's convention)."""
    x, y, w, h = box
    return round((px - x) * k), round((y + h - py) * k)

UPPER_BOX = (-21, -21, 42, UPPER + 42)
FORE_BOX = (-22, -21, 44, FORE + 36)
HAND_BOX = (-22, -10, 44, 50)
DATE_BOX = (-11, -15, 22, 30)

def outputs():
    out = []
    def add(name, inner, box, k, pivot=(0, 0)):
        w, h = round(box[2] * k), round(box[3] * k)
        out.append((f"loader/{name}.png", box_doc(inner, box, k), w, h, *pivot_px(box, k, *pivot)))
    for kind in FACES:
        add(f"face_{kind}", eating_face(kind), FACE_BOX, FACE_PX)
    for col in THOBES:
        add(f"arm_upper_{col}", arm_upper(col), UPPER_BOX, BONE_PX)
        add(f"arm_fore_{col}", arm_fore(col), FORE_BOX, BONE_PX)
    add("hand_open", hand_open(), HAND_BOX, BONE_PX)
    add("hand_pinch", hand_pinch(), HAND_BOX, BONE_PX)
    add("date", date(), DATE_BOX, DATE_PX)
    add("basket_back", basket_back(), BASKET_BOX, BASKET_PX)
    add("basket_front", basket_front(), BASKET_BOX, BASKET_PX)
    return out

if __name__ == "__main__":
    root = sys.argv[1] if len(sys.argv) > 1 else "bust_out"
    specs = []
    for path, svg, w, h, px, py in outputs():
        p = os.path.join(root, path.replace(".png", ".svg"))
        os.makedirs(os.path.dirname(p), exist_ok=True)
        with open(p, "w", encoding="utf-8") as fh:
            fh.write(svg)
        specs.append({"file": path, "width": w, "height": h, "pivot": {"x": px, "y": py}})
    with open(os.path.join(root, "specs.json"), "w", encoding="utf-8") as fh:
        json.dump(specs, fh, indent=1)
    print(len(specs), "images")
