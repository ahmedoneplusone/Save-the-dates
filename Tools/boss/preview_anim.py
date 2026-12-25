import math, os, sys
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rig, anim
from preview import scene

HERE = os.path.dirname(os.path.abspath(__file__))
REF = os.path.join(HERE, 'ref')
NET_SQ = Image.open(os.path.join(REF, 'net_square.png')).convert('RGBA')      # 62 units at 4 px per unit
NET_CIRCLE = Image.open(os.path.join(REF, 'net_circle.png')).convert('RGBA')


def paste_center(c, im, at, origin, scale, size_units, alpha=1.0, ang=0.0, sx=1.0, sy=1.0):
    w = max(1, int(size_units * scale * sx)); h = max(1, int(size_units * scale * sy))
    j = im.resize((w, h), Image.LANCZOS)
    if ang:
        j = j.rotate(-ang, resample=Image.BICUBIC, expand=True)
    if alpha < 1:
        a = j.split()[3].point(lambda v: int(v * alpha))
        j.putalpha(a)
    x = (at[0] - origin[0]) * scale - j.width / 2
    y = (at[1] - origin[1]) * scale - j.height / 2
    c.alpha_composite(j, (int(x), int(y)))


def block(c, centre, origin, scale, squash=(1, 1)):
    d = ImageDraw.Draw(c)
    w, h = 46 * squash[0], 46 * squash[1]
    x0 = (centre[0] - w / 2 - origin[0]) * scale; y0 = (centre[1] - h / 2 - origin[1]) * scale
    d.rounded_rectangle([x0, y0, x0 + w * scale, y0 + h * scale], radius=8 * scale, fill=(240, 140, 46, 255))
    d.rounded_rectangle([x0 + 9 * scale, y0 + 15 * scale, x0 + w * scale - 9 * scale, y0 + 31 * scale], radius=7 * scale, fill=(60, 30, 70, 220))
    # the stem it hangs from
    cx = (centre[0] - origin[0]) * scale
    d.line([cx, y0 - 10 * scale, cx, y0], fill=(230, 180, 60, 255), width=int(3 * scale))


def frames(tag='a', hip=470, scale=4):
    out = []
    x0, y0 = -4, hip - 120
    target = (150, hip - 70)
    dt = 1 / 15
    # two steps up
    t = 0.0
    base = hip + 2 * anim.STEP
    while t < 2 * anim.STEP_TIME:
        n = int(t / anim.STEP_TIME); u = (t - n * anim.STEP_TIME) / anim.STEP_TIME
        p = anim.step_pose(base - n * anim.STEP, u, -anim.STEP)
        c = scene(x0, y0, 200, 170, scale)
        block(c, target, (x0, y0), scale)
        rig.render(p, tag, c, (x0, y0), scale)
        out.append(c); t += dt
    # a throw
    t = 0.0
    while t < anim.THROW_END + 0.5:
        p, net = anim.throw_pose(hip, t, target)
        c = scene(x0, y0, 200, 170, scale)
        squash = (1, 1)
        wrap = None
        if t >= anim.THROW_LAND:
            k = min(1.0, (t - anim.THROW_LAND) / 0.32)
            # loose, then pulled tight: from 1.3 times its size to its own, overshooting a little
            s = 1.0 + 0.3 * (1 - k) - 0.06 * math.sin(math.pi * k)
            wrap = (s, (1 - k) * 6.0)
            q = math.sin(math.pi * min(1.0, k * 1.2))
            squash = (1 - 0.05 * q, 1 + 0.03 * q)
        block(c, target, (x0, y0), scale, squash)
        if wrap:
            paste_center(c, NET_SQ, (target[0], target[1] + 0), (x0, y0), scale, 62 * wrap[0], ang=wrap[1])
            if t >= anim.THROW_LAND + 0.24:
                kk = min(1.0, (t - anim.THROW_LAND - 0.24) / 0.12)
                tie = rig.part('net_tie')
                paste_center(c, tie, (target[0], target[1] - 28), (x0, y0), scale, 22 * (0.6 + 0.4 * kk), alpha=kk, sy=15 / 22)
        cord = None
        if net is not None:
            x, y, k = net
            cord = (x, y)
            open_k = anim.win(k, 0.3, 0.8)
            if open_k < 1:
                paste_center(c, rig.part('net_ball'), (x, y), (x0, y0), scale, 16 * (1 + 0.6 * open_k), alpha=1 - open_k, ang=k * 300)
            if open_k > 0:
                paste_center(c, NET_CIRCLE, (x, y), (x0, y0), scale, 62 * (0.3 + 1.0 * open_k), alpha=open_k, ang=k * 120, sy=0.6 + 0.4 * open_k)
        elif anim.THROW_LAND <= t < anim.THROW_LET_GO:
            cord = (target[0], target[1] - 28)
        rig.render(p, tag, c, (x0, y0), scale, cord_to=cord)
        out.append(c); t += dt
    return out


if __name__ == '__main__':
    fr = frames()
    fr[0].save(os.path.join(HERE, 'out', 'climb_a.gif'), save_all=True, append_images=fr[1:], duration=67, loop=0, disposal=2)
    # contact sheet: every 2nd frame
    pick = fr[::2]
    cols = 6
    w, h = pick[0].width // 2, pick[0].height // 2
    rows = (len(pick) + cols - 1) // cols
    sheet = Image.new('RGBA', (cols * w, rows * h), (255, 255, 255, 255))
    for i, f in enumerate(pick):
        sheet.alpha_composite(f.resize((w, h), Image.LANCZOS), ((i % cols) * w, (i // cols) * h))
    sheet.save(os.path.join(HERE, 'out', 'climb_sheet.png'))
    print(len(fr), sheet.size)
