"""Art for update 1.5: the shop strips of the ball skins with their trails, and the boosts drawn for the نبّاطة and the
bow (المطّاط الذهبي, الوتر الذهبي, كيس الحصى, جعبة السهام). Same flat style and pipeline as Tools/weapons."""
import math, os, random, re, sys, json
S = '/tmp/claude-0/-home-claude/6e8e3615-99ff-5da5-8755-bcf05d1bd992/scratchpad/'
sys.path.insert(0, S + 'wpn')
import designs as D
import game_art as G
G.OUT = S + 'u15/out/'
G.ENTRIES.clear()

def ball_inner(path):
    t = open(path).read()
    m = re.search(r'<g transform="scale\([0-9.]+\)">(<circle r="12".*?)</g>', t, re.S)
    return m.group(1)

BALLS = {
    'classic': S + 'art/out/play/ball.svg', 'blue': S + 'art/out/gear/skin_ball_blue.svg', 'yellow': S + 'art/out/gear/skin_ball_yellow.svg',
    'green': S + 'art/out/gear/skin_ball_green.svg', 'black': S + 'art/out/gear/skin_ball_black.svg',
}
def ball(name, r=10.5):
    return f'<g transform="rotate(-18) scale({r/12:.3f})">{ball_inner(BALLS[name])}</g>'

def streak(c, op=0.55, w=13):
    return (f'<path d="M-4 {-w/2} L -150 -1.5 L -150 1.5 L -4 {w/2} Z" fill="url(#st)"/>',
            f'<linearGradient id="st" x1="1" y1="0" x2="0" y2="0"><stop offset="0" stop-color="{c}" stop-opacity="{op}"/><stop offset="1" stop-color="{c}" stop-opacity="0"/></linearGradient>')

def strip_classic():                     # white chalk dust, like a ball off a chalked line
    rnd = random.Random(3)
    s, d = streak('#FFFFFF', 0.7)
    puffs = ''.join(f'<circle cx="{-18-i*15+rnd.uniform(-3,3):.1f}" cy="{rnd.uniform(-6,6):.1f}" r="{6.8-i*0.55:.1f}" fill="#FFFFFF" stroke="#E2DCCF" stroke-width="0.8" opacity="{0.85-i*0.09:.2f}"/>' for i in range(8))
    specks = ''.join(f'<circle cx="{-14-rnd.random()*110:.0f}" cy="{rnd.uniform(-11,11):.1f}" r="{rnd.uniform(0.6,1.4):.1f}" fill="#FFFFFF" opacity="0.9"/>' for i in range(22))
    return D.svg(s + puffs + specks + ball('classic'), vb=D.rvb(), defs=d)

def strip_blue():                        # water
    s, d = streak('#5CA8FF', 0.55)
    rib = ''.join(f'<path d="M-8 0 C -30 {-8+i*2} -55 {8-i*2} -80 0 S -120 -6 -140 0" fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="round" opacity="{op}"/>'
                  for i, (w, op, c) in enumerate(((9, 0.5, '#4C9BFF'), (6, 0.6, '#8CC4FF'), (3, 0.75, '#E6F2FF'))))
    drops = ''.join(f'<path d="M{-30-i*22} {(-1)**i*10} q 2.4 -4.6 0 -7 q -2.4 2.4 0 7 z" fill="#4C9BFF" opacity="0.85"/><circle cx="{-41-i*22}" cy="{(-1)**(i+1)*10}" r="2" fill="none" stroke="#9CCBFF" stroke-width="0.9"/>' for i in range(5))
    return D.svg(s + rib + drops + ball('blue'), vb=D.rvb(), defs=d)

def strip_yellow():                      # sun sparkles
    s, d = streak('#FFC93C', 0.65)
    rnd = random.Random(8)
    st = ''.join(D.star4(-18 - i*14, rnd.uniform(-10, 10), 1.15 - i*0.08, ('#FFD447', '#FFFFFF', '#FFE27A')[i % 3], 1 - i*0.09) for i in range(9))
    dots = ''.join(f'<circle cx="{-16-rnd.random()*110:.0f}" cy="{rnd.uniform(-10,10):.1f}" r="{rnd.uniform(0.7,1.5):.1f}" fill="#FFE27A"/>' for i in range(16))
    glow = '<circle r="15" fill="#FFE27A" opacity="0.35"/>'
    return D.svg(s + dots + st + glow + ball('yellow'), vb=D.rvb(), defs=d)

def blade(x, y, a, s, c, op):
    return f'<path transform="translate({x:.1f} {y:.1f}) rotate({a:.0f}) scale({s:.2f})" d="M0 0 C 1.6 -3 2 -6 1 -9 C 2.6 -6 3.4 -3 2.4 0 Z" fill="{c}" opacity="{op:.2f}"/>'

def strip_green():                       # bits of grass
    s, d = streak('#5BC97A', 0.5)
    rnd = random.Random(5)
    bl = ''.join(blade(-16 - i*9 + rnd.uniform(-3, 3), rnd.uniform(-9, 9), rnd.uniform(-160, 160), 1.25 - i*0.05, ('#2FA36B', '#5BC97A', '#8FE3A8')[i % 3], 1 - i*0.06) for i in range(14))
    lv = ''.join(D.leaf(-24 - i*26, math.sin(i*1.4)*8, i*53, 0.9 - i*0.1, '#3DBE6C', '#1F6E3A', 0.95 - i*0.15) for i in range(5))
    return D.svg(s + bl + lv + ball('green'), vb=D.rvb(), defs=d)

def strip_black():                       # smoke
    s, d = streak('#4A4550', 0.5)
    rnd = random.Random(11)
    sm = ''.join(f'<circle cx="{-20-i*15+rnd.uniform(-3,3):.1f}" cy="{rnd.uniform(-4,4)-i*0.6:.1f}" r="{5.5+i*0.9:.1f}" fill="{("#5A5560","#6E6874","#4A4550")[i%3]}" opacity="{0.7-i*0.07:.2f}"/>' for i in range(9))
    return D.svg(s + sm + ball('black'), vb=D.rvb(), defs=d)

STRIPS = [('classic', 'الكلاسيكية', strip_classic), ('blue', 'زرقاء', strip_blue), ('yellow', 'صفراء', strip_yellow), ('green', 'خضراء', strip_green), ('black', 'سوداء', strip_black)]

# ---- the boosts with a نبّاطة or a bow
def sparkles(pts):
    return ''.join(D.star4(x, y, s, c) for x, y, s, c in pts)

def boost_band():                         # المطّاط الذهبي: the street slingshot with golden bands
    body = (D.tube(D.FORK, '#8C5428', '#BE7C40', '#E3A86A') + D.wrap(18, '#2EC4A0') + D.wrap(27, '#2EC4A0') + D.tips('#8C5428', '#BE7C40')
            + D.bands('#FFC93C', ('#B7861A', '#F0B93A'), w=5.4)
            + sparkles(((-24, -30, 0.9, '#FFE27A'), (25, -12, 0.7, '#FFFFFF'), (-17, 30, 0.75, '#FFD447'), (19, 44, 0.6, '#FFE27A'))))
    return D.svg(body, vb=(-34, -40, 68, 100))

def boost_string():                       # الوتر الذهبي: the Bedouin bow with a golden string
    s = D.bow_bedouin()
    s = s.replace('<path d="M9 -52 L 9 52" stroke="#F4ECDC" stroke-width="1.3"/>',
                  '<path d="M9 -52 L 9 52" stroke="#FFE27A" stroke-width="5" opacity="0.45"/><path d="M9 -52 L 9 52" stroke="#FFC93C" stroke-width="2.4"/>', 1)
    assert 'FFC93C' in s
    s = s.replace('</svg>', sparkles(((16, -40, 0.9, '#FFE27A'), (16, 22, 0.75, '#FFD447'), (2, -26, 0.6, '#FFFFFF'))) + '</svg>')
    return s

def boost_pebble_bag():                   # كيس الحصى: the bag of the boost, with حصى
    sack = '<path d="M556.5 1259 c -8 0, -10 -14, -2 -18 l -2 -5 h8 l-2 5 c 8 4, 6 18, -2 18 Z" fill="#C99A55"/>'
    def peb(x, y, k, seed, rot):
        return f'<g transform="translate({x} {y}) rotate({rot}) scale({k})">{D.rock("#B09E84", "#DCD0BC", "#F6F0E6", seed=seed)}</g>'
    pebbles = peb(553.9, 1252.6, 0.27, 2, -10) + peb(558.8, 1253.0, 0.25, 5, 25) + peb(556.4, 1249.3, 0.26, 9, 5)
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="74" height="108" viewBox="547.25 1234 18.5 27"><defs></defs>{sack}{pebbles}</svg>'

def boost_quiver():                       # جعبة السهام: the quiver of the boost
    return D.quiver()

if __name__ == '__main__':
    os.makedirs(G.OUT, exist_ok=True)
    for key, name, f in STRIPS:
        G.sprite(f(), D.rvb(), f'ammo/ballstrip_{key}.png', 0.5, (-60, 0), 'gear', f'{name}: the ball skin and its trail, for the shop')
    G.sprite(boost_band(), (-34, -40, 68, 100), 'gear/boost_band.png', 0.62, (0, 10), 'gear', 'Boost icon with the نبّاطة: golden bands (المطّاط الذهبي, every hit counts twice)')
    G.sprite(boost_string(), (-34, -60, 60, 120), 'gear/boost_string.png', 0.52, (-4, 0), 'gear', 'Boost icon with a bow: golden string (الوتر الذهبي, every hit counts twice)')
    G.sprite(boost_pebble_bag(), (547.25, 1234, 18.5, 27), 'gear/boost_pebble_bag.png', 1.6, (556.5, 1247.5), 'gear', 'Boost icon with the نبّاطة: a bag of حصى (كيس الحصى, +3 shots)')
    G.sprite(boost_quiver(), (-34, -60, 68, 110), 'gear/boost_quiver.png', 0.5, (0, -5), 'gear', 'Boost icon with a bow: a quiver of arrows (جعبة السهام, +3 shots)')
    json.dump(G.ENTRIES, open(S + 'u15/entries15.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print(len(G.ENTRIES), 'sprites')
