import math, os, sys
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rig
HERE = os.path.dirname(os.path.abspath(__file__))
TRUNK = Image.open(os.path.join(HERE, 'ref', 'bg_palms_left_trunk.png')).convert('RGBA')   # 3 px per unit, centred at (195, 422)

def scene(x0, y0, w, h, scale):
    """The sky and the left trunk for board rect (x0, y0, w, h) at scale px per unit."""
    c = Image.new('RGBA', (int(w * scale), int(h * scale)), (150, 205, 235, 255))
    px0, py0 = x0 * 3, 1266 + (y0 - 422) * 3
    crop = TRUNK.crop((int(px0), int(py0), int(px0 + w * 3), int(py0 + h * 3))).resize(c.size, Image.LANCZOS)
    c.alpha_composite(crop)
    return c

if __name__ == '__main__':
    scale = 8
    frames = []
    for tag, hip in (('a', 470), ('b', 400)):
        p = rig.Pose(hip)
        x0, y0 = -4, hip - 66
        c = scene(x0, y0, 80, 100, scale)
        rig.render(p, tag, c, (x0, y0), scale)
        if tag == 'b': c = c.transpose(Image.FLIP_LEFT_RIGHT)
        frames.append(c)
    W = sum(f.width for f in frames) + 20
    out = Image.new('RGBA', (W, frames[0].height), (255, 255, 255, 255))
    x = 0
    for f in frames: out.alpha_composite(f, (x, 0)); x += f.width + 20
    out.save(os.path.join(HERE, 'out', 'pose_static.png'))
    print(out.size)
