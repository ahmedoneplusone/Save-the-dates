# The teen kid of الحق التمر (update 1.2): every dress-up layer, shop icon, ready-look preview and pose, as SVG.
# Standard library only, so the same file runs on the PC: python kit.py OUT_DIR writes the SVGs and specs.json
# (size and pivot of each image for Resources/Art/manifest.json).
#
# Coordinates: the body is drawn on a 440 x 800 concept canvas (C) with his feet at (220, 758); the head is drawn
# around the point between his eyes (H), which sits at C (220, 186). The dress-up canvas is the game's shared
# 768 x 1280 sprite (viewBox 139 245 192 320, 4 px a unit, feet at 235, 546), so C maps there by scale S.
import json, math, os, sys

SK, SKS, SKD = "#D99B6E", "#C07F55", "#9E6340"          # skin, shade, line
HAIR, HAIRH = "#1E1A22", "#3E3747"
INK, BLUSH, MOUTH, TONGUE = "#3C3D55", "#F4877C", "#7C2735", "#FF8D9F"
SHOE, SHOED, SOLE = "#FF6B57", "#D94B3A", "#F3F3F7"
SOCK, BAND = "#FFFFFF", "#17A05D"
SHADOW = "#2E2340"
# thobe colours: cloth, shade, accent (collar line, buttons, pocket); the same as the shop's thobe icons
THOBES = {
    "white": ("#F9FAFE", "#DCE2F0", "#B4BCD4"), "sugar": ("#F6ECDA", "#E4D3B5", "#BFA984"),
    "grey": ("#CFD4DE", "#B0B7C6", "#8A92A6"), "navy": ("#46557F", "#364368", "#A5B1D2"),
    "brown": ("#A07A5C", "#846148", "#D2B191"), "green": ("#2FA36B", "#258757", "#A6E3C3"),
}
GHUTRA = ("#FFFFFF", "#E3E7F1", "#C9D0E0")               # cloth, fold shade, inner side
S = 0.42                                                  # concept units -> dress-up canvas units
FEET = (220, 758)
HEAD = (220, 186)
NECK = (220, 268)                                         # the head turns here
SHOULDER = (290, 318)                                     # the front arm turns here

DEFS = """<defs>
<linearGradient id="fadeG" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3A3441"/><stop offset="0.55" stop-color="#4F4857" stop-opacity="0.85"/><stop offset="1" stop-color="#6A6070" stop-opacity="0.05"/></linearGradient>
<pattern id="shm" width="10" height="10" patternUnits="userSpaceOnUse"><rect width="10" height="10" fill="#FFFFFF"/><rect y="3.6" width="10" height="2.8" fill="#E8384F"/><rect x="3.6" width="2.8" height="10" fill="#E8384F"/><rect x="3.6" y="3.6" width="2.8" height="2.8" fill="#B01F37"/></pattern>
<pattern id="shmS" width="10" height="10" patternUnits="userSpaceOnUse"><rect width="10" height="10" fill="#E2E5F0"/><rect y="3.6" width="10" height="2.8" fill="#C92E44"/><rect x="3.6" width="2.8" height="10" fill="#C92E44"/><rect x="3.6" y="3.6" width="2.8" height="2.8" fill="#9C1B30"/></pattern>
<pattern id="shmD" width="10" height="10" patternUnits="userSpaceOnUse"><rect width="10" height="10" fill="#CBD0DE"/><rect y="3.6" width="10" height="2.8" fill="#A92539"/><rect x="3.6" width="2.8" height="10" fill="#A92539"/><rect x="3.6" y="3.6" width="2.8" height="2.8" fill="#86172A"/></pattern>
<linearGradient id="pouchG" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFFFFF"/><stop offset="1" stop-color="#E4E7EF"/></linearGradient>
</defs>"""

_uid = [0]
def uid(p):
    _uid[0] += 1
    return f"{p}{_uid[0]}"

def lerp(a, b, t):
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)

def f(v):
    return f"{v:.1f}".rstrip("0").rstrip(".")

def limb(pts, w, color, cap="round"):
    d = "M" + " L".join(f"{f(x)} {f(y)}" for x, y in pts)
    return f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{w}" stroke-linecap="{cap}" stroke-linejoin="round"/>'

def at(p, inner, rot=0, sc=1):
    return f'<g transform="translate({f(p[0])} {f(p[1])}) rotate({f(rot)}) scale({sc})">{inner}</g>'

# ====================================================================== head (H)
FACE = "M0 -86 C42 -86 70 -58 70 -14 C70 24 62 52 43 72 C31 85 16 93 0 93 C-16 93 -31 85 -43 72 C-62 52 -70 24 -70 -14 C-70 -58 -42 -86 0 -86 Z"

def head_base():
    return (f'<ellipse cx="-72" cy="2" rx="12" ry="19" fill="{SK}"/><ellipse cx="-73" cy="3" rx="6" ry="11" fill="{SKS}"/>'
            f'<ellipse cx="72" cy="2" rx="12" ry="19" fill="{SK}"/><ellipse cx="73" cy="3" rx="6" ry="11" fill="{SKS}"/>'
            f'<path d="{FACE}" fill="{SK}"/>'
            f'<path d="M58 -30 C70 0 64 40 46 66 C32 80 16 88 0 88 C30 76 54 44 58 -30 Z" fill="{SKS}" opacity="0.45"/>')

def eyes(kind, look=(0, 0)):
    lx, ly = look
    s = []
    if kind in ("cool", "determined"):
        cid = uid("eye")
        L = "M-44 2 C-38 -9 -20 -10 -12 -2 C-14 9 -23 13 -29 13 C-36 13 -42 8 -44 2 Z"
        R = "M44 2 C38 -9 20 -10 12 -2 C14 9 23 13 29 13 C36 13 42 8 44 2 Z"
        s.append(f'<clipPath id="{cid}"><path d="{L} {R}"/></clipPath>')
        s.append(f'<path d="{L}" fill="#FFFFFF"/><path d="{R}" fill="#FFFFFF"/>')
        s.append(f'<g clip-path="url(#{cid})"><ellipse cx="{-27 + lx}" cy="{3 + ly}" rx="7.5" ry="8.5" fill="{HAIR}"/>'
                 f'<ellipse cx="{29 + lx}" cy="{3 + ly}" rx="7.5" ry="8.5" fill="{HAIR}"/>'
                 f'<circle cx="{-24 + lx}" cy="{-1 + ly}" r="2.6" fill="#FFFFFF"/><circle cx="{32 + lx}" cy="{-1 + ly}" r="2.6" fill="#FFFFFF"/></g>')
        lid = 4.5 if kind == "cool" else 5.5
        s.append(f'<path d="M-46 1 C-39 -11 -20 -12 -10 -3" fill="none" stroke="{HAIR}" stroke-width="{lid}" stroke-linecap="round"/>'
                 f'<path d="M46 1 C39 -11 20 -12 10 -3" fill="none" stroke="{HAIR}" stroke-width="{lid}" stroke-linecap="round"/>')
        if kind == "determined":
            s.append(f'<path d="M-44 -1 C-36 -7 -22 -6 -12 -2 L-12 -6 C-22 -10 -38 -10 -44 -4 Z" fill="{SK}"/>'
                     f'<path d="M44 -1 C36 -7 22 -6 12 -2 L12 -6 C22 -10 38 -10 44 -4 Z" fill="{SK}"/>')
    elif kind == "wide":
        s.append('<ellipse cx="-28" cy="0" rx="15" ry="16" fill="#FFFFFF"/><ellipse cx="28" cy="0" rx="15" ry="16" fill="#FFFFFF"/>')
        s.append(f'<circle cx="{-28 + lx}" cy="{1 + ly}" r="6.5" fill="{HAIR}"/><circle cx="{28 + lx}" cy="{1 + ly}" r="6.5" fill="{HAIR}"/>'
                 f'<circle cx="{-26 + lx}" cy="{-2 + ly}" r="2.2" fill="#FFFFFF"/><circle cx="{30 + lx}" cy="{-2 + ly}" r="2.2" fill="#FFFFFF"/>')
    elif kind == "happy":
        s.append(f'<path d="M-42 4 Q-28 -12 -14 4" fill="none" stroke="{HAIR}" stroke-width="5.5" stroke-linecap="round"/>'
                 f'<path d="M42 4 Q28 -12 14 4" fill="none" stroke="{HAIR}" stroke-width="5.5" stroke-linecap="round"/>')
    return "".join(s)

def bar(x1, y1, x2, y2, t1=7.0, t2=4.5):
    dx, dy = x2 - x1, y2 - y1
    L = math.hypot(dx, dy) or 1
    nx, ny = -dy / L, dx / L
    mx, my = (x1 + x2) / 2 + nx * -2.5, (y1 + y2) / 2 + ny * -2.5
    return (f'<path d="M{f(x1 + nx * t1 / 2)} {f(y1 + ny * t1 / 2)} Q{f(mx + nx * (t1 + t2) / 4)} {f(my + ny * (t1 + t2) / 4)} {f(x2 + nx * t2 / 2)} {f(y2 + ny * t2 / 2)} '
            f'L{f(x2 - nx * t2 / 2)} {f(y2 - ny * t2 / 2)} Q{f(mx - nx * (t1 + t2) / 4)} {f(my - ny * (t1 + t2) / 4)} {f(x1 - nx * t1 / 2)} {f(y1 - ny * t1 / 2)} Z" fill="{HAIR}"/>')

BROWS = {  # (inner x,y) -> (outer x,y) for his right brow (the viewer's left); the other mirrors, lifted by the third value
    "smirk": ((-10, -22), (-46, -24), -6), "cool": ((-10, -22), (-46, -25), 0), "determined": ((-10, -15), (-46, -25), 0),
    "wide": ((-11, -33), (-46, -32), 0), "happy": ((-11, -28), (-46, -29), 0),
}

def brows(kind):
    (ix, iy), (ox, oy), lift = BROWS[kind]
    return bar(ix, iy, ox, oy, 8.5, 5) + bar(-ix, iy + lift, -ox, oy + lift, 8.5, 5)

def mouth(kind):
    if kind == "smirk":
        return (f'<path d="M-17 49 Q3 58 23 43" fill="none" stroke="{INK}" stroke-width="4.5" stroke-linecap="round"/>'
                f'<path d="M25 40 q4 3 2 8" fill="none" stroke="{SKD}" stroke-width="2.4" stroke-linecap="round"/>')
    if kind == "grin":
        return (f'<path d="M-24 42 Q0 50 24 42 Q18 68 0 69 Q-18 68 -24 42 Z" fill="{MOUTH}"/>'
                '<path d="M-19 44 Q0 50 19 44 L18 50 Q0 54 -18 50 Z" fill="#FFFFFF"/>'
                f'<ellipse cx="0" cy="61" rx="9" ry="5" fill="{TONGUE}"/>')
    if kind == "shout":
        return (f'<path d="M-16 42 Q0 38 16 42 Q20 64 0 72 Q-20 64 -16 42 Z" fill="{MOUTH}"/>'
                '<path d="M-13 43 Q0 40 13 43 L12 47 Q0 45 -12 47 Z" fill="#FFFFFF"/>'
                f'<ellipse cx="0" cy="64" rx="9" ry="5.5" fill="{TONGUE}"/>')
    if kind == "o":
        return f'<ellipse cx="0" cy="54" rx="10" ry="13" fill="{MOUTH}"/><ellipse cx="0" cy="61" rx="6" ry="4" fill="{TONGUE}"/>'
    return f'<path d="M-15 51 Q0 48 15 51" fill="none" stroke="{INK}" stroke-width="4.5" stroke-linecap="round"/>'

EXPR = {  # face: (eyes, brows, mouth)
    "smirk": ("cool", "smirk", "smirk"), "grin": ("cool", "cool", "grin"), "joy": ("happy", "happy", "grin"),
    "shout": ("wide", "wide", "shout"), "shock": ("wide", "wide", "o"), "determined": ("determined", "determined", "flat"),
}

def face(expr="smirk", look=(0, 0)):
    e, b, m = EXPR[expr]
    return (f'<ellipse cx="-44" cy="31" rx="11" ry="6" fill="{BLUSH}" opacity="0.35"/><ellipse cx="44" cy="31" rx="11" ry="6" fill="{BLUSH}" opacity="0.35"/>'
            + eyes(e, look) + brows(b)
            + f'<path d="M-7 25 Q0 31 7 25" fill="none" stroke="{SKD}" stroke-width="3.2" stroke-linecap="round"/>' + mouth(m))

def bandaid():
    return ('<g transform="translate(-47 18) rotate(28)"><rect x="-14" y="-6" width="28" height="12" rx="6" fill="#F3CDA6"/>'
            '<rect x="-5" y="-6" width="10" height="12" fill="#E2B184"/><circle cx="-9" cy="-1.5" r="1" fill="#D9A273"/>'
            '<circle cx="-9" cy="2" r="1" fill="#D9A273"/><circle cx="9" cy="-1.5" r="1" fill="#D9A273"/><circle cx="9" cy="2" r="1" fill="#D9A273"/></g>')

# ---------------------------------------------------------------- haircuts (all with faded sides)
def fade_cap(top=-52):
    return (f'<path d="M-72 -4 L-64 -28 C-50 -46 -28 {top} 0 {top} C28 {top} 50 -46 64 -28 L72 -4 '
            f'C77 -46 52 -89 0 -89 C-52 -89 -77 -46 -72 -4 Z" fill="url(#fadeG)"/>')

def curls(pts, hl=()):
    s = "".join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{HAIR}"/>' for x, y, r in pts)
    s += "".join(f'<path d="M{f(x - r * 0.55)} {f(y - r * 0.25)} A {f(r * 0.7)} {f(r * 0.7)} 0 0 1 {f(x + r * 0.15)} {f(y - r * 0.62)}" fill="none" stroke="{HAIRH}" stroke-width="3.2" stroke-linecap="round"/>' for x, y, r in hl)
    return s

def strokes(d, w=3.2):
    return f'<path d="{d}" fill="none" stroke="{HAIRH}" stroke-width="{w}" stroke-linecap="round"/>'

def hair(style):
    if style == "kadash":      # curly top, faded sides: the teen's own look
        base = f'<path d="M-62 -50 C-68 -96 -34 -118 0 -118 C34 -118 68 -96 62 -50 C40 -62 -40 -62 -62 -50 Z" fill="{HAIR}"/>'
        top = [(-60, -58, 13), (-58, -78, 15), (-46, -96, 17), (-27, -109, 18), (-6, -115, 18), (15, -114, 18), (35, -105, 17), (51, -90, 16),
               (60, -71, 14), (61, -54, 11), (-44, -60, 14), (-26, -64, 15), (-8, -66, 15), (11, -64, 15), (29, -62, 14), (45, -58, 12),
               (-34, -84, 17), (-12, -92, 18), (10, -91, 18), (31, -84, 17), (-16, -52, 11), (2, -50, 12), (20, -51, 10), (-31, -50, 9)]
        hl = [(-27, -109, 18), (15, -114, 18), (51, -90, 16), (-26, -64, 15), (11, -64, 15), (-34, -84, 17), (31, -84, 17), (2, -50, 12)]
        return fade_cap() + base + curls(top, hl)
    if style == "spiky":
        d = ("M-62 -44 C-66 -66 -60 -80 -52 -86 C-54 -96 -46 -106 -36 -104 C-34 -116 -20 -124 -10 -116 C-2 -130 18 -130 22 -116 "
             "C34 -124 50 -114 46 -100 C60 -100 66 -86 60 -76 C68 -66 66 -54 62 -44 C44 -58 -44 -58 -62 -44 Z")
        return fade_cap(-50) + f'<path d="{d}" fill="{HAIR}"/>' + strokes("M-30 -100 Q-24 -88 -26 -76 M-2 -114 Q4 -100 0 -84 M28 -106 Q30 -92 24 -80", 3)
    if style == "marines":     # very short all over, high and tight
        return (fade_cap(-58) + f'<path d="M-56 -50 C-58 -80 -36 -94 0 -95 C36 -94 58 -80 56 -50 C40 -60 20 -62 0 -62 C-20 -62 -40 -60 -56 -50 Z" fill="{HAIR}"/>'
                + strokes("M-30 -80 h6 M-10 -86 h6 M12 -85 h6 M32 -78 h6 M-20 -70 h6 M2 -74 h6 M22 -70 h6", 3))
    if style == "captain":     # a high quiff, swept up and back from the forehead
        d = ("M-60 -40 C-66 -64 -64 -86 -50 -100 C-40 -118 -14 -130 12 -129 C38 -128 56 -114 61 -94 C65 -78 64 -60 60 -44 "
             "C52 -56 40 -61 26 -61 C14 -61 4 -65 -4 -74 C-14 -63 -32 -57 -46 -51 C-52 -48 -57 -45 -60 -40 Z")
        return (fade_cap(-46) + f'<path d="{d}" fill="{HAIR}"/>'
                + strokes("M-38 -106 C-18 -124 18 -126 46 -108", 4) + strokes("M-26 -88 C-8 -102 22 -104 48 -88") + strokes("M-2 -74 C8 -84 26 -88 44 -80", 2.6))
    if style == "naem":        # smooth straight hair with a full fringe down to the brows
        d = ("M-66 -30 C-72 -80 -44 -108 0 -108 C44 -108 72 -80 66 -30 Q60 -32 56 -26 Q52 -34 46 -36 Q40 -30 34 -27 Q32 -36 26 -39 "
             "Q20 -32 14 -29 Q12 -38 4 -41 Q-2 -34 -8 -31 Q-10 -40 -18 -43 Q-24 -37 -30 -33 Q-32 -42 -40 -45 Q-46 -40 -52 -36 Q-56 -42 -60 -42 Q-64 -36 -66 -30 Z")
        return fade_cap(-40) + f'<path d="{d}" fill="{HAIR}"/>' + strokes("M-40 -92 Q0 -102 40 -92", 4) + strokes("M-52 -70 Q0 -82 52 -70")
    if style == "combed":      # a neat side part, combed over to one side
        d = ("M-63 -40 C-68 -70 -56 -94 -30 -102 C-10 -108 30 -110 52 -96 C64 -86 68 -64 64 -42 C56 -52 42 -58 24 -60 "
             "C6 -62 -16 -60 -34 -58 C-46 -54 -56 -48 -63 -40 Z")
        return (fade_cap(-48) + f'<path d="{d}" fill="{HAIR}"/>'
                + f'<path d="M-34 -59 C-34 -70 -32 -80 -27 -89" fill="none" stroke="{SKS}" stroke-width="2.6" stroke-linecap="round"/>'
                + strokes("M-20 -92 Q12 -106 48 -90 M-20 -78 Q16 -90 56 -68 M-24 -66 Q6 -73 40 -63 M-42 -84 Q-52 -78 -57 -64"))
    if style == "fringe":      # what shows under a شماغ or غترة
        return f'<path d="M-46 -62 C-30 -70 30 -70 46 -62 C38 -52 30 -56 23 -49 C17 -55 9 -51 1 -46 C-7 -51 -15 -55 -21 -49 C-28 -55 -37 -51 -46 -62 Z" fill="{HAIR}"/>'
    raise ValueError(style)

HAIR_TOP = {"kadash": -133, "spiky": -128, "marines": -95, "captain": -124, "naem": -106, "combed": -107}

# ---------------------------------------------------------------- head wear
def _wrap_paint(kind):
    if kind == "shemagh":
        return "url(#shm)", "url(#shmS)", "url(#shmD)"
    return GHUTRA

def wrap_back(kind):
    """The cloth behind the head, lying on the shoulders (drawn over the thobe, under the face): its dark inner side."""
    c, cs, cd = _wrap_paint(kind)
    d = ("M0 -112 C52 -112 90 -80 94 -24 C97 26 104 84 118 128 C124 142 120 150 108 152 L60 140 C56 116 50 98 40 90 "
         "L-40 90 C-50 98 -56 116 -60 140 L-108 152 C-120 150 -124 142 -118 128 C-104 84 -97 26 -94 -24 C-90 -80 -52 -112 0 -112 Z")
    return f'<path d="{d}" fill="{cd}"/>'

def wrap_front(kind):
    """The cloth framing his face, flaring over the shoulders, its two ends hanging on his chest."""
    c, cs, cd = _wrap_paint(kind)
    line = cs if kind == "ghutra" else "#C92E44"
    half = ("M0 -114 C54 -114 92 -82 94 -24 C96 26 104 84 120 132 C126 150 124 176 112 198 C104 212 84 220 64 212 "
            "C54 190 50 150 52 114 C54 90 58 70 62 54 C68 28 68 0 66 -26 C62 -50 36 -62 8 -61 L0 -68 Z")
    inner = ("M66 -26 C68 0 68 28 62 54 C58 70 54 90 52 114 C50 150 54 190 64 212 C66 196 62 160 62 120 "
             "C62 96 66 76 72 56 C78 30 78 0 74 -24 Z")
    fold = "M92 40 C98 90 106 140 106 190 M76 112 C78 150 80 180 84 208"
    side = (f'<path d="{half}" fill="{c}"/><path d="{inner}" fill="{cs}"/>'
            f'<path d="{fold}" fill="none" stroke="{line}" stroke-width="3" stroke-linecap="round" opacity="0.9"/>')
    if kind == "shemagh":
        side += '<path d="M68 214 l-1 10 M78 217 l0 10 M88 217 l1 10 M98 213 l2 9 M107 206 l3 8" stroke="#E8384F" stroke-width="2.6" stroke-linecap="round"/>'
    return (side + f'<g transform="scale(-1 1)">{side}</g>'
            + f'<path d="M-30 -62 Q0 -76 30 -62" fill="none" stroke="{line}" stroke-width="3" stroke-linecap="round"/>')

def agal():
    cord = "#1E1A22"
    return (f'<path d="M-84 -66 C-60 -92 60 -92 84 -66" fill="none" stroke="{cord}" stroke-width="9" stroke-linecap="round"/>'
            f'<path d="M-78 -80 C-56 -104 56 -104 78 -80" fill="none" stroke="{cord}" stroke-width="9" stroke-linecap="round"/>'
            f'<path d="M-50 -84 C-20 -94 20 -94 50 -84 M-46 -98 C-18 -106 18 -106 46 -98" fill="none" stroke="#4A4452" stroke-width="2.2" stroke-linecap="round"/>')

def taqiyah():
    dots = "".join(f'<circle cx="{x}" cy="{y}" r="2.6" fill="#DDE2EE"/>' for y, xs in
                   ((-118, (-24, -8, 8, 24)), (-104, (-46, -30, -14, 2, 18, 34, 50)), (-90, (-56, -40, -24, -8, 8, 24, 40, 56)),
                    (-76, (-62, -46, -30, -14, 2, 18, 34, 50, 62))) for x in xs)
    return (f'<path d="M-72 -60 C-74 -108 -40 -134 0 -134 C40 -134 74 -108 72 -60 C48 -68 -48 -68 -72 -60 Z" fill="#FFFFFF"/>'
            + dots + '<path d="M-72 -60 C-48 -70 48 -70 72 -60 L72 -53 C48 -62 -48 -62 -72 -53 Z" fill="#E3E7F1"/>')

# ---------------------------------------------------------------- glasses
def glasses(kind):
    arms = f'<path d="M-47 -5 L-70 -9 M47 -5 L70 -9" stroke="{{c}}" stroke-width="4" stroke-linecap="round"/>'
    if kind == "round":
        c = "#2A2632"
        return (arms.replace("{c}", c) + f'<circle cx="-28" cy="1" r="18" fill="#FFFFFF" fill-opacity="0.18" stroke="{c}" stroke-width="4.5"/>'
                f'<circle cx="29" cy="1" r="18" fill="#FFFFFF" fill-opacity="0.18" stroke="{c}" stroke-width="4.5"/>'
                f'<path d="M-10 -1 Q0 -7 11 -1" fill="none" stroke="{c}" stroke-width="4" stroke-linecap="round"/>')
    if kind == "sun":
        c = "#1E1A22"
        lens = "M-49 -10 C-49 -16 -11 -16 -9 -9 C-8 6 -14 16 -30 16 C-44 16 -50 6 -49 -10 Z"
        return (arms.replace("{c}", c) + f'<path d="{lens}" fill="{c}"/><g transform="scale(-1 1) translate(-1 0)"><path d="{lens}" fill="{c}"/></g>'
                f'<path d="M-10 -8 Q0 -12 11 -8" fill="none" stroke="{c}" stroke-width="5" stroke-linecap="round"/>'
                '<path d="M-40 -6 L-30 6 M-34 -8 L-27 1 M20 -6 L30 6 M26 -8 L33 1" stroke="#6E6878" stroke-width="2.6" stroke-linecap="round"/>')
    if kind == "colour":
        c = "#2FBFA0"
        return (arms.replace("{c}", c) + f'<rect x="-48" y="-14" width="38" height="30" rx="11" fill="#E6FFF8" fill-opacity="0.35" stroke="{c}" stroke-width="5"/>'
                f'<rect x="10" y="-14" width="38" height="30" rx="11" fill="#E6FFF8" fill-opacity="0.35" stroke="{c}" stroke-width="5"/>'
                f'<path d="M-10 -2 Q0 -7 10 -2" fill="none" stroke="{c}" stroke-width="4.5" stroke-linecap="round"/>')
    if kind == "stars":
        c = "#FFC233"
        def star(cx, cy, r):
            pts = []
            for i in range(10):
                a = -math.pi / 2 + i * math.pi / 5
                rr = r if i % 2 == 0 else r * 0.52
                pts.append(f"{f(cx + rr * math.cos(a))} {f(cy + rr * math.sin(a))}")
            return f'<path d="M{" L".join(pts)} Z" fill="#FF8DB5" fill-opacity="0.45" stroke="{c}" stroke-width="4.5" stroke-linejoin="round"/>'
        return (arms.replace("{c}", c) + star(-28, 3, 24) + star(29, 3, 24)
                + f'<path d="M-9 -2 Q0 -7 10 -2" fill="none" stroke="{c}" stroke-width="4.5" stroke-linecap="round"/>')
    raise ValueError(kind)

# ====================================================================== body (C)
def shadow():
    return f'<ellipse cx="220" cy="762" rx="112" ry="13" fill="{SHADOW}" opacity="0.13"/>'

def shoe(cx, cy, flip=1):
    return (f'<g transform="translate({f(cx)} {f(cy)}) scale({flip} 1)">'
            f'<path d="M-30 4 C-31 -10 -18 -16 -2 -15 C12 -14 22 -8 26 0 C29 6 29 10 27 13 L-30 13 C-33 10 -33 7 -30 4 Z" fill="{SHOE}"/>'
            f'<path d="M-32 9 L28 9 L27 16 Q0 19 -31 16 Z" fill="{SOLE}"/>'
            '<path d="M-8 -12 l5 6 M0 -13 l5 6 M8 -12 l5 6" stroke="#FFFFFF" stroke-width="2.6" stroke-linecap="round"/>'
            f'<path d="M14 -4 Q22 0 24 8" fill="none" stroke="{SHOED}" stroke-width="3" stroke-linecap="round"/></g>')

STANCE = ((192, 646), (188, 728), (248, 646), (252, 728))

def leg(top, ankle, flip):
    return (limb([top, ankle], 27, SK) + limb([lerp(top, ankle, 0.62), ankle], 30, SOCK, "butt")
            + limb([lerp(top, ankle, 0.68), lerp(top, ankle, 0.74)], 31, BAND, "butt") + shoe(ankle[0] + 8 * flip, ankle[1] + 14, flip))

def legs(stance=STANCE):
    l1, l2, r1, r2 = stance
    return leg(l1, l2, -1) + leg(r1, r2, 1)

def leg3(hip, knee, ankle, flip):
    """A bent leg (hip to knee to ankle) for the action poses."""
    s = limb([hip, knee, ankle], 27, SK)
    s += limb([lerp(knee, ankle, 0.5), ankle], 30, SOCK, "butt") + limb([lerp(knee, ankle, 0.58), lerp(knee, ankle, 0.68)], 31, BAND, "butt")
    ang = math.degrees(math.atan2(ankle[1] - knee[1], ankle[0] - knee[0])) - 90
    return s + at(ankle, shoe(-8 * flip, 14, flip), ang * 0.5)

def neck():
    return (f'<path d="M202 252 L202 300 Q220 310 238 300 L238 252 Z" fill="{SK}"/>'
            f'<path d="M202 270 Q220 286 238 270 L238 262 Q220 276 202 262 Z" fill="{SKS}" opacity="0.6"/>')

def thobe(col, hem=646):
    c, cs, cd = THOBES[col]
    return (f'<path d="M200 294 C180 296 160 300 148 310 C138 318 136 334 138 350 L132 520 C130 580 130 620 131 {hem} Q220 {hem + 9} 309 {hem} C310 620 310 580 308 520 L302 350 C304 334 302 318 292 310 C280 300 260 296 240 294 Z" fill="{c}"/>'
            f'<path d="M282 330 C296 340 300 360 300 380 L308 {hem - 2} Q300 {hem + 3} 288 {hem + 4} L284 420 C284 380 284 350 282 330 Z" fill="{cs}"/>'
            f'<path d="M168 {hem - 40} Q176 {hem - 10} 172 {hem + 4} M236 {hem - 52} Q244 {hem - 20} 240 {hem + 6}" fill="none" stroke="{cs}" stroke-width="4" stroke-linecap="round"/>'
            f'<path d="M198 290 C206 299 234 299 242 290 L245 301 C234 311 206 311 195 301 Z" fill="{c}" stroke="{cd}" stroke-width="2"/>'
            f'<rect x="216" y="306" width="8" height="78" rx="3" fill="{cs}"/><circle cx="220" cy="320" r="3" fill="{cd}"/><circle cx="220" cy="342" r="3" fill="{cd}"/>'
            f'<path d="M248 344 h28" stroke="{cd}" stroke-width="3" stroke-linecap="round"/><rect x="266" y="330" width="5" height="16" rx="2" fill="#3B82F6"/>')

def hand(at_, frm, kind, side):
    x, y = at_
    ang = math.degrees(math.atan2(at_[1] - frm[1], at_[0] - frm[0]))
    if kind == "thumb":
        return (f'<g transform="translate({f(x)} {f(y)})"><rect x="-17" y="-15" width="34" height="30" rx="13" fill="{SK}"/>'
                f'<rect x="{-2 if side > 0 else -8}" y="-36" width="11" height="26" rx="5.5" fill="{SK}"/>'
                f'<path d="M-15 -4 h28 M-15 4 h28" stroke="{SKS}" stroke-width="2" stroke-linecap="round"/></g>')
    if kind == "fist":
        return (f'<g transform="translate({f(x)} {f(y)}) rotate({f(ang - 90)})"><rect x="-15" y="-10" width="30" height="27" rx="12" fill="{SK}"/>'
                f'<path d="M-13 4 h26" stroke="{SKS}" stroke-width="2" stroke-linecap="round"/></g>')
    return (f'<g transform="translate({f(x)} {f(y)}) rotate({f(ang - 90)})"><ellipse cx="0" cy="6" rx="15" ry="17" fill="{SK}"/>'
            f'<ellipse cx="{-12 * side}" cy="0" rx="5" ry="10" fill="{SK}" transform="rotate({-25 * side} {-12 * side} 0)"/></g>')

def arm(sh, el, wr, col, kind="open", side=1):
    """An arm in the thobe with the sleeve rolled to the middle of the forearm."""
    c, cs, _ = THOBES[col]
    cuff = lerp(el, wr, 0.42)
    return (limb([sh, el, wr], 26, SK) + limb([sh, el, cuff], 36, c) + limb([lerp(el, cuff, 0.6), cuff], 39, cs, "butt")
            + limb([lerp(el, cuff, 0.6), lerp(el, cuff, 0.86)], 39, c, "butt") + hand(wr, el, kind, side))

BACK_ARM = ((152, 318), (134, 416), (146, 500))       # his right arm, hanging; the hand holds a corner of the pouch
THUMB_ARM = ((290, 318), (336, 402), (330, 330))      # his left arm, thumb up
HEM_ARM = ((290, 318), (302, 414), (296, 500))        # his left arm, down, holding the other corner of the pouch

def back_arm(col):
    return arm(*BACK_ARM, col, "open", 1)

def thumb_arm(col):
    return arm(*THUMB_ARM, col, "thumb", -1)

def hem_arm(col):
    return arm(*HEM_ARM, col, "fist", -1)

def scarf():
    """A شماغ thrown over his left shoulder: the street teen's touch (hidden when he wears one on his head)."""
    return ('<path d="M238 292 C262 296 290 304 298 318 C306 334 308 380 306 470 L274 476 C276 400 274 350 266 326 C258 314 246 306 234 304 Z" fill="url(#shm)"/>'
            '<path d="M296 330 C304 360 306 420 306 470 L294 472 C294 420 292 372 286 340 Z" fill="url(#shmS)"/>'
            '<path d="M274 476 l-2 14 M282 475 l-1 14 M290 474 l0 14 M298 473 l1 14 M306 472 l2 14" stroke="#E8384F" stroke-width="3" stroke-linecap="round"/>')

POUCH_RIM = (220, 500)

def pouch():
    """The thobe's hem lifted into a pouch for catching dates. Drawn white: the game tints it the thobe's colour."""
    return ('<path d="M136 497 C138 542 176 578 220 580 C264 578 302 542 304 497 C276 512 164 512 136 497 Z" fill="url(#pouchG)"/>'
            '<path d="M136 497 C164 512 276 512 304 497" fill="none" stroke="#E2E5EE" stroke-width="7" stroke-linecap="round"/>'
            '<path d="M166 522 Q186 552 212 568 M276 526 Q262 552 238 566" fill="none" stroke="#DADEE8" stroke-width="3.4" stroke-linecap="round"/>')

def ball(cx, cy, r=34):
    k = r / 12.0
    return (f'<g transform="translate({f(cx)} {f(cy)}) scale({f(k)})"><circle r="12" fill="#FFFFFF"/>'
            '<path d="M0 -4.8 L4.6 -1.5 L2.8 3.9 L-2.8 3.9 L-4.6 -1.5 Z" fill="#3C3D55"/>'
            '<path d="M-4 -11.2 Q 0 -12.4 4 -11.2 L 2.4 -9 L -2.4 -9 Z M10.4 -5.6 Q 12 -1.8 11.6 2 L 9.2 0.6 L 9.4 -3.8 Z M-10.4 -5.6 Q -12 -1.8 -11.6 2 L -9.2 0.6 L -9.4 -3.8 Z M-7 9.6 Q -3.6 11.8 0 11.9 L -1.4 9.6 L -5.4 8.4 Z M7 9.6 Q 3.6 11.8 0 11.9 L 1.4 9.6 L 5.4 8.4 Z" fill="#3C3D55"/>'
            '<path d="M-12 0 A 12 12 0 0 0 12 0 A 12 9 0 0 1 -12 0 Z" fill="#DADDEA" opacity="0.7"/></g>')

def slingshot(x, y, rot=0, s=1.0):
    return at((x, y), '<path d="M0 34 L0 6 M0 6 L-14 -22 M0 6 L14 -22" fill="none" stroke="#8B5A2B" stroke-width="8" stroke-linecap="round"/>'
                      '<path d="M-14 -22 Q0 -4 14 -22" fill="none" stroke="#E8384F" stroke-width="3"/>', rot, s)

# ====================================================================== assembling
def H(inner, dx=0, dy=0, rot=0):
    """Head pieces at the head point, optionally moved and turned on the neck."""
    g = f'<g transform="translate({f(HEAD[0] + dx)} {f(HEAD[1] + dy)})">{inner}</g>'
    return f'<g transform="rotate({f(rot)} {NECK[0]} {NECK[1]})">{g}</g>' if rot else g

def wrap_of(head):
    return "shemagh" if head in ("shmagh", "shmagh_iqal") else "ghutra" if head in ("ghutra", "ghutra_iqal") else None

def head_pieces(head="none", cut="kadash", specs=None, expr="smirk", look=(0, 0), back=True):
    """The head layers in the game's order (back cloth, head, hair, face, plaster, front cloth or cap, agal, glasses)."""
    w = wrap_of(head)
    s = [wrap_back(w) if (w and back) else "", head_base(), hair("fringe" if w else cut), face(expr, look), bandaid()]
    s.append(wrap_front(w) if w else taqiyah() if head == "taqiya" else "")
    s.append(agal() if head in ("shmagh_iqal", "ghutra_iqal") else "")
    s.append(glasses(specs) if specs else "")
    return "".join(s)

def head_back_cloth(head):
    """The back of a شماغ or غترة on its own, so it can be drawn UNDER the body as the game draws it."""
    w = wrap_of(head)
    return H(wrap_back(w)) if w else ""

def kid(col="white", head="none", cut="kadash", specs=None, expr="smirk"):
    """The dress-up kid as the game stacks him: thumbs up, the ball at his feet is drawn by the game."""
    # the back of the شماغ hangs BEHIND the body (KidPortrait slot 3): drawn over it, it covered his chest like a bib
    s = shadow() + head_back_cloth(head) + legs() + neck() + thobe(col) + back_arm(col)
    if not wrap_of(head):
        s += scarf()
    return s + H(head_pieces(head, cut, specs, expr, back=False)) + thumb_arm(col)

def cheer(col="white", head="none", cut="kadash", specs=None):
    """Both fists up, jumping (the Eid and National Day looks)."""
    g = head_back_cloth(head) + leg3((200, 610), (176, 668), (196, 714), -1) + leg3((244, 610), (272, 664), (252, 708), 1)
    g += neck() + thobe(col, hem=630)
    g += arm((152, 318), (108, 252), (118, 172), col, "fist", 1) + arm((290, 318), (334, 252), (324, 172), col, "fist", -1)
    if not wrap_of(head):
        g += scarf()
    g += H(head_pieces(head, cut, specs, "joy", (0, -2), back=False))
    return (f'<ellipse cx="222" cy="764" rx="92" ry="11" fill="{SHADOW}" opacity="0.11"/>'
            f'<g transform="translate(0 -26)">{g}</g>'
            '<path d="M84 128 l-22 -14 M100 96 l-10 -22 M356 128 l22 -14 M340 96 l10 -22" stroke="#FFB020" stroke-width="6" stroke-linecap="round"/>')

def thobe_kick(col):
    c, cs, cd = THOBES[col]
    return (f'<path d="M200 294 C180 296 160 300 148 310 C138 318 136 334 138 350 L132 520 C130 580 130 620 131 646 Q190 660 246 646 '
            f'Q292 632 326 604 C318 560 310 540 308 520 L302 350 C304 334 302 318 292 310 C280 300 260 296 240 294 Z" fill="{c}"/>'
            f'<path d="M282 330 C296 340 300 360 300 380 L318 590 Q300 610 286 616 L284 420 C284 380 284 350 282 330 Z" fill="{cs}"/>'
            f'<path d="M198 290 C206 299 234 299 242 290 L245 301 C234 311 206 311 195 301 Z" fill="{c}" stroke="{cd}" stroke-width="2"/>'
            f'<rect x="216" y="306" width="8" height="78" rx="3" fill="{cs}"/><circle cx="220" cy="320" r="3" fill="{cd}"/><circle cx="220" cy="342" r="3" fill="{cd}"/>'
            f'<path d="M248 344 h28" stroke="{cd}" stroke-width="3" stroke-linecap="round"/><rect x="266" y="330" width="5" height="16" rx="2" fill="#3B82F6"/>')

def kick(col="white", cut="kadash"):
    """The title screen: kicking the football, the شماغ flying off his shoulder."""
    s = [f'<ellipse cx="236" cy="768" rx="130" ry="13" fill="{SHADOW}" opacity="0.12"/>']
    s.append(leg3((206, 600), (200, 668), (196, 730), -1))
    s.append(neck() + thobe_kick(col))
    s.append(leg3((290, 612), (318, 624), (352, 612), 1))
    s.append(arm((152, 318), (104, 384), (66, 424), col, "open", 1))
    s.append(f'<g transform="rotate(-6 290 320)">{scarf()}</g>')
    s.append(arm((290, 318), (334, 352), (360, 316), col, "fist", -1))
    s.append(ball(400, 592, 30) + '<path d="M440 560 l26 -10 M444 590 l30 0 M440 620 l26 10" stroke="#9AA3BE" stroke-width="5" stroke-linecap="round"/>')
    s.append(H(head_pieces("none", cut, None, "determined", (5, 1)), 2, 0, 4))
    return "".join(s)

def ball_arrives(col="white", cut="kadash"):
    """Level 4's card: the football has come, he holds it up, the نبّاطة hangs from his other hand."""
    s = shadow() + legs() + neck() + thobe(col)
    s += arm((152, 318), (132, 416), (142, 498), col, "fist", 1) + slingshot(142, 538, 170, 1.05)
    s += scarf()
    s += H(head_pieces("none", cut, None, "grin", (4, -5)), 0, 0, -3)
    s += arm((290, 318), (338, 250), (322, 172), col, "open", -1) + ball(322, 122, 36)
    s += '<path d="M368 96 l18 -12 M374 128 l22 0 M354 72 l8 -14 M280 86 l-14 -12" stroke="#FFB020" stroke-width="6" stroke-linecap="round"/>'
    return s

# ====================================================================== output
def svg_doc(inner, vb, w, h):
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{vb}" width="{w}" height="{h}">{DEFS}{inner}</svg>'

def on_canvas(innerC):
    """A layer on the shared dress-up canvas: 768 x 1280 px, pivot at his feet (384, 76 from the bottom)."""
    return svg_doc(f'<g transform="translate(235 546) scale({S}) translate({-FEET[0]} {-FEET[1]})">{innerC}</g>', "139 245 192 320", 768, 1280)

def framed(innerC, x0, y0, w, h, k):
    """A picture of a C region (x0, y0, w, h in concept units) at k px a unit."""
    return svg_doc(innerC, f"{f(x0)} {f(y0)} {f(w)} {f(h)}", round(w * k), round(h * k))

CUTS = ["kadash", "naem", "spiky", "marines", "combed", "captain"]
LOOKS = {   # the shop's ready looks: (thobe, head, glasses, cut, pose)
    "school": ("white", "none", "round", "combed", "idle"), "eid": ("white", "shmagh_iqal", None, "kadash", "cheer"),
    "winter": ("brown", "ghutra", None, "kadash", "idle"), "kashta": ("grey", "none", "sun", "marines", "idle"),
    "captain": ("navy", "none", "colour", "spiky", "idle"), "national_day": ("green", "ghutra", None, "kadash", "cheer"),
}

def outputs():
    """(path under Resources/Art, svg, width, height, pivot x, pivot y from the bottom)"""
    out = []
    def part(name, innerC):
        out.append((f"shop/parts/{name}.png", on_canvas(innerC), 768, 1280, 384, 76))
    part("shadow", shadow())
    for col in THOBES:
        part(f"body_{col}", legs() + neck() + thobe(col) + back_arm(col))
        part(f"arm_front_{col}", thumb_arm(col))
        part(f"arm_hem_{col}", hem_arm(col))
    part("scarf", scarf())
    part("head_base", H(head_base()))
    part("face_default", H(face("smirk")))
    part("accessory_bandaid", H(bandaid()))
    for cut in CUTS + ["fringe"]:
        part(f"hair_{cut}", H(hair(cut)))
    for w in ("ghutra", "shemagh"):
        part(f"headwear_{w}_back", H(wrap_back(w)))
        part(f"headwear_{w}_front", H(wrap_front(w)))
    part("headwear_agal", H(agal()))
    part("headwear_taqiyah", H(taqiyah()))
    for g in ("round", "sun", "colour", "stars"):
        part(f"glasses_{g}", H(glasses(g)))
    # the pouch: 72 x 44 canvas units (288 x 176 px), the rim's middle at (36, 8), which is its pivot
    out.append(("shop/parts/thobe_pouch.png", svg_doc(f'<g transform="translate(36 8) scale({S}) translate({-POUCH_RIM[0]} {-POUCH_RIM[1]})">{pouch()}</g>', "0 0 72 44", 288, 176), 288, 176, 144, 144))
    # shop icons: heads at 1 px a unit, all in the same frame so they show at the same size
    def head_icon(name, inner, half_w=96):
        out.append((f"shop/{name}.png", framed(H(inner), HEAD[0] - half_w, HEAD[1] - 150, half_w * 2, 254, 1), half_w * 2, 254, half_w, 127))
    for cut in CUTS:
        head_icon(f"icon_hair_{cut}", head_pieces("none", cut))
    head_icon("icon_head_none", head_pieces("none"))
    head_icon("icon_head_taqiyah", head_pieces("taqiya"))
    for h, n in (("shmagh", "shemagh"), ("shmagh_iqal", "shemagh_agal"), ("ghutra", "ghutra"), ("ghutra_iqal", "ghutra_agal")):
        head_icon(f"icon_head_{n}", head_pieces(h), 112)
    head_icon("icon_glasses_none", head_pieces("none"))
    for g in ("round", "sun", "colour", "stars"):
        head_icon(f"icon_glasses_{g}", head_pieces("none", "kadash", g))
    for col in THOBES:
        out.append((f"shop/icon_thobe_{col}.png", framed(neck() + thobe(col) + back_arm(col) + scarf() + thumb_arm(col), 116, 284, 236, 276, 1), 236, 276, 118, 138))
    # ready looks: the whole kid, all at one scale
    for name, (col, head, specs, cut, pose) in LOOKS.items():
        inner = cheer(col, head, cut, specs) if pose == "cheer" else kid(col, head, cut, specs)
        out.append((f"shop/look_{name}.png", framed(inner, 0, 30, 440, 760, 0.8), 352, 608, 176, 26))
    # the title screen and level 4's card
    out.append(("title/kid.png", framed(kick(), 236 - 260 / 1.15, 758 - 854 / 1.15, 645 / 1.15, 903 / 1.15, 1.15), 645, 903, 260, 49))
    out.append(("kid/pose_ball_arrives.png", framed(ball_arrives(), 220 - 165 / 0.84, 778 - 615 / 0.84, 330 / 0.84, 615 / 0.84, 0.84), 330, 615, 165, 17))
    return out

if __name__ == "__main__":
    root = sys.argv[1] if len(sys.argv) > 1 else "teen_out"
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
