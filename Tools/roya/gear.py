"""Her special shots and الدوّامة (update 1.7): each as a نبّاطة shot (gear/<x>_rock, 142 px), a football-mode ball and card
icon (gear/<x>_ball, 256 px), and an arrow (gear/<x>_arrow, 189 x 63, pointing right). Drawn in a 100-unit box, scaled."""
import json, os, subprocess, sys
OUT = sys.argv[1]
os.makedirs(os.path.join(OUT, 'gear'), exist_ok=True)
entries = []

def candy():
    # a sweet in a twisted wrapper, pink and yellow stripes
    return ('<path d="M18 50 L 2 34 L 6 50 L 2 66 Z" fill="#FF8FB8"/><path d="M82 50 L 98 34 L 94 50 L 98 66 Z" fill="#FF8FB8"/>'
            '<path d="M18 50 L 6 42 M18 50 L 6 58 M82 50 L 94 42 M82 50 L 94 58" stroke="#E2457F" stroke-width="2"/>'
            '<defs><clipPath id="c"><ellipse cx="50" cy="50" rx="33" ry="27"/></clipPath></defs>'
            '<ellipse cx="50" cy="50" rx="33" ry="27" fill="#FFC93C"/>'
            '<g clip-path="url(#c)">' + ''.join('<path d="M%d 10 L %d 90" stroke="#FF5FA2" stroke-width="8"/>' % (x, x - 24) for x in range(20, 120, 18)) + '</g>'
            '<ellipse cx="50" cy="50" rx="33" ry="27" fill="none" stroke="#C2346A" stroke-width="2.4"/>'
            '<ellipse cx="38" cy="38" rx="10" ry="5" fill="#FFFFFF" opacity="0.7" transform="rotate(-20 38 38)"/>')

def henna():
    # a round henna drop, rich red-brown, with a white lace pattern drawn on it
    g = ('<circle cx="50" cy="50" r="34" fill="#A8432A"/><circle cx="50" cy="50" r="34" fill="none" stroke="#6E2414" stroke-width="2.4"/>')
    g += '<circle cx="50" cy="50" r="7" fill="none" stroke="#FFF1E0" stroke-width="2.4"/>'
    for i in range(8):
        g += '<path d="M50 50 m 0 -11 q 6 -9 0 -18 q -6 9 0 18" fill="none" stroke="#FFF1E0" stroke-width="2" transform="rotate(%d 50 50)"/>' % (i * 45)
    g += ''.join('<circle cx="%.1f" cy="%.1f" r="1.8" fill="#FFF1E0"/>' % (50 + 27 * __import__('math').cos(a / 8 * 6.283), 50 + 27 * __import__('math').sin(a / 8 * 6.283)) for a in range(8))
    g += '<ellipse cx="38" cy="36" rx="9" ry="5" fill="#FFFFFF" opacity="0.35" transform="rotate(-30 38 36)"/>'
    return g

def incense():
    # a chip of بخور: dark and glossy, glowing at one edge, a curl of smoke
    return ('<path d="M22 60 L 30 34 L 58 26 L 80 40 L 76 66 L 48 76 Z" fill="#4A2E42"/>'
            '<path d="M30 34 L 58 26 L 80 40 L 56 46 Z" fill="#6E4A62"/>'
            '<path d="M48 76 L 76 66 L 72 60 L 46 70 Z" fill="#FF8A2E"/><path d="M50 73 L 72 65" stroke="#FFE0A0" stroke-width="2"/>'
            '<path d="M40 30 C 30 20, 46 14, 38 4 M56 26 C 64 16, 52 10, 60 2" stroke="#C9BCD8" stroke-width="4" fill="none" stroke-linecap="round" opacity="0.85"/>'
            '<ellipse cx="44" cy="42" rx="8" ry="3.4" fill="#FFFFFF" opacity="0.35" transform="rotate(-18 44 42)"/>')

def top():
    # a wooden spinning top: coloured bands, a steel tip, the cord wound round it
    return ('<path d="M20 38 C 20 26, 80 26, 80 38 L 54 84 L 46 84 Z" fill="#D9A15A"/>'
            '<path d="M22 44 L 78 44 L 73 52 L 27 52 Z" fill="#E2457F"/><path d="M30 60 L 70 60 L 66 67 L 34 67 Z" fill="#2E9C5E"/>'
            '<path d="M38 74 L 62 74 L 58 79 L 42 79 Z" fill="#3F7FD8"/>'
            '<ellipse cx="50" cy="34" rx="30" ry="9" fill="#F0C27A"/><ellipse cx="50" cy="34" rx="30" ry="9" fill="none" stroke="#A86B2E" stroke-width="2"/>'
            '<rect x="45" y="18" width="10" height="16" rx="4" fill="#A86B2E"/>'
            '<path d="M47 84 L 50 96 L 53 84 Z" fill="#9AA3B5"/>'
            '<path d="M24 47 C 40 50, 60 50, 76 47 M28 56 C 42 58, 58 58, 72 56" stroke="#FFFFFF" stroke-width="1.6" fill="none" opacity="0.7"/>'
            '<ellipse cx="38" cy="32" rx="8" ry="2.6" fill="#FFFFFF" opacity="0.5"/>')

def arrow(head):
    # an arrow pointing right (189 x 63 at 6 px a unit: 31.5 x 10.5 units); the shot's own head on its tip
    return ('<svg xmlns="http://www.w3.org/2000/svg" width="189" height="63" viewBox="0 0 189 63">'
            '<path d="M14 31.5 L 140 31.5" stroke="#B88A46" stroke-width="5" stroke-linecap="round"/>'
            '<path d="M8 20 L 34 31.5 L 8 43 L 18 31.5 Z" fill="#F4ECDC" stroke="#C9BCA6" stroke-width="1.5"/>'
            '<g transform="translate(128 1.5) scale(0.6)">%s</g></svg>' % head)

for name, fn, note in (('candy', candy, 'حفنة القرقيعان'), ('henna', henna, 'نقش الحناء'), ('incense', incense, 'المبخرة'), ('top', top, 'الدوّامة')):
    body = fn()
    for kind, size, ppu, box in (('rock', 142, 6.0, '-18 -18 136 136'), ('ball', 256, 4, '-6 -6 112 112')):
        p = os.path.join(OUT, 'gear', '%s_%s' % (name, kind))
        open(p + '.svg', 'w').write('<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="%s">%s</svg>' % (size, size, box, body))
        subprocess.run(['rsvg-convert', '-w', str(size), '-h', str(size), p + '.svg', '-o', p + '.png'], check=True)
        entries.append({'name': 'gear/%s_%s' % (name, kind), 'file': 'gear/%s_%s.png' % (name, kind), 'category': 'gear', 'width': size, 'height': size,
                        'pxPerUnit': ppu, 'pivot': {'x': size / 2, 'y': size / 2}, 'svg': 'gear/%s_%s.svg' % (name, kind),
                        'notes': '%s (update 1.7): %s' % (note, 'a shot for the نبّاطة and her tools, in flight and as its icon' if kind == 'rock' else 'with the football, and its card icon')})
    p = os.path.join(OUT, 'gear', '%s_arrow' % name)
    open(p + '.svg', 'w').write(arrow(body))
    subprocess.run(['rsvg-convert', '-w', '189', '-h', '63', p + '.svg', '-o', p + '.png'], check=True)
    entries.append({'name': 'gear/%s_arrow' % name, 'file': 'gear/%s_arrow.png' % name, 'category': 'gear', 'width': 189, 'height': 63, 'pxPerUnit': 6.0,
                    'pivot': {'x': 94.5, 'y': 31.5}, 'svg': 'gear/%s_arrow.svg' % name, 'notes': '%s (update 1.7): as an arrow, pointing right' % note})
json.dump(entries, open(os.path.join(OUT, 'manifest_gear.json'), 'w'), ensure_ascii=False, indent=1)
print(len(entries))
