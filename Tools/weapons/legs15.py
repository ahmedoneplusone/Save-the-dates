"""With a weapon he stands on both legs (update 1.5, the developer's phone test: "he looks like he's missing a leg").
The armless bodies came from the football body, whose back leg is bent behind the thobe, ready to kick. Here that bent
leg goes (the trouser grey and its white highlight below the hem, left of the شماغ's tail) and the standing leg with its
shoe is copied 140 px to the right, drawn behind the thobe and the شماغ."""
import os, sys
import numpy as np
from PIL import Image
GREY = np.array([225, 229, 240])
DX, DY = 140, -3

def near(a, c, tol):
    return (np.abs(a[..., :3] - np.array(c)) <= tol).all(-1)

def fix(path_in, path_out):
    a = np.array(Image.open(path_in).convert('RGBA')).astype(np.int32); H, W = a.shape[:2]
    thobe = a[1060, 430, :3].copy()
    out = a.copy()
    # 1. the bent leg: below the hem, x 398..511 (the شماغ's tail starts at 512), rows 1078..1114
    for x in range(398, 512):
        col = a[:, x]
        y = 1040
        while y < 1114 and col[y, 3] > 200 and not near(col[y:y+1], GREY, 3)[0] and not (col[y, :3] >= 250).all():
            y += 1                                    # down through the thobe (and its darker edge) to the hem
        hem = y
        for yy in range(hem, 1116):
            p = col[yy]
            if p[3] == 0: continue
            d_thobe = np.abs(p[:3] - thobe).sum(); d_grey = np.abs(p[:3] - GREY).sum()
            if yy == hem and d_thobe < d_grey + 40 and d_thobe > 6:
                # the hem's soft edge: keep it as thobe, as see-through as it was thobe
                f = max(0.0, min(1.0, 1 - d_thobe / max(1, np.abs(GREY - thobe).sum())))
                out[yy, x, :3] = thobe; out[yy, x, 3] = int(255 * f)
            else:
                out[yy, x, 3] = 0
    # 2. the second leg: the standing leg and its shoe (x 228..388, below the hem), copied to the right, behind the body
    leg = np.zeros_like(a)
    src = a[1086:1218, 228:389]
    m = src[..., 3] > 0
    ys, xs = np.nonzero(m)
    leg[1086 + ys + DY, 228 + xs + DX] = src[ys, xs]
    # its top reaches up under the hem (hidden there), so no gap shows between the thobe and the new leg
    top = a[1092, 294:362]
    for yy in range(1066, 1089):
        row = leg[yy + DY, 294 + DX:362 + DX]
        fill = (top[:, 3] > 0) & (row[:, 3] == 0)
        row[fill] = top[fill]
    img = Image.fromarray(np.clip(leg, 0, 255).astype(np.uint8), 'RGBA')
    img.alpha_composite(Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), 'RGBA'))
    os.makedirs(os.path.dirname(path_out), exist_ok=True)
    img.save(path_out)

if __name__ == '__main__':
    src, dst = sys.argv[1], sys.argv[2]
    for c in ('white', 'sugar', 'grey', 'navy', 'brown', 'green'):
        fix(os.path.join(src, 'body_%s_armless.png' % c), os.path.join(dst, 'body_%s_armless.png' % c))
