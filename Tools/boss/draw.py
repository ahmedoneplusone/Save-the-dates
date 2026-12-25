"""Tiny vector helpers for the game's flat art: shapes in board units, drawn 4x supersampled and reduced.
Every part records its pivot (the joint it turns about) for the art manifest."""
import json, math, os
from PIL import Image, ImageDraw, ImageChops

SS = 4


def hexc(h, a=255):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


class Part:
    """A canvas w x h board units at ppu pixels per unit; (0,0) is the top-left, y down."""

    def __init__(self, name, w, h, pivot, ppu=6):
        self.name, self.w, self.h, self.pivot, self.ppu = name, w, h, pivot, ppu
        self.k = ppu * SS
        self.im = Image.new('RGBA', (round(w * self.k), round(h * self.k)), (0, 0, 0, 0))

    # ---- coordinates
    def P(self, x, y):
        return (x * self.k, y * self.k)

    def layer(self):
        return Image.new('RGBA', self.im.size, (0, 0, 0, 0))

    def draw(self, im=None):
        return ImageDraw.Draw(im or self.im)

    # ---- shapes (each can go to a separate layer for masking)
    def poly(self, pts, fill, im=None):
        self.draw(im).polygon([self.P(*p) for p in pts], fill=fill)

    def ellipse(self, cx, cy, rx, ry, fill, im=None):
        self.draw(im).ellipse([self.P(cx - rx, cy - ry), self.P(cx + rx, cy + ry)], fill=fill)

    def circle(self, cx, cy, r, fill, im=None):
        self.ellipse(cx, cy, r, r, fill, im)

    def capsule(self, p0, p1, r0, r1, fill, im=None):
        """A tapered limb: circles at both ends joined by their tangent quad."""
        (x0, y0), (x1, y1) = p0, p1
        dx, dy = x1 - x0, y1 - y0
        L = math.hypot(dx, dy) or 1e-6
        nx, ny = -dy / L, dx / L
        pts = [(x0 + nx * r0, y0 + ny * r0), (x1 + nx * r1, y1 + ny * r1), (x1 - nx * r1, y1 - ny * r1), (x0 - nx * r0, y0 - ny * r0)]
        self.poly(pts, fill, im)
        self.circle(x0, y0, r0, fill, im)
        self.circle(x1, y1, r1, fill, im)

    def line(self, pts, width, fill, im=None, joint='curve'):
        d = self.draw(im)
        d.line([self.P(*p) for p in pts], fill=fill, width=max(1, round(width * self.k)), joint=joint)
        r = width / 2
        for p in (pts[0], pts[-1]):
            self.circle(p[0], p[1], r, fill, im)

    def rrect(self, x0, y0, x1, y1, r, fill, im=None):
        self.draw(im).rounded_rectangle([self.P(x0, y0), self.P(x1, y1)], radius=r * self.k, fill=fill)

    # ---- masks
    @staticmethod
    def mask_of(layer):
        return layer.split()[3]

    def paste_masked(self, src, mask):
        """Composite src onto the part, only where mask (an L image) is set."""
        m = ImageChops.multiply(src.split()[3], mask)
        s = src.copy()
        s.putalpha(m)
        self.im.alpha_composite(s)

    def comp(self, layer):
        self.im.alpha_composite(layer)

    # ---- output
    def save(self, folder, entries, prefix='boss/'):
        os.makedirs(folder, exist_ok=True)
        W, H = round(self.w * self.ppu), round(self.h * self.ppu)
        out = self.im.resize((W, H), Image.LANCZOS)
        path = os.path.join(folder, self.name + '.png')
        out.save(path, optimize=True)
        px, py = self.pivot
        entries.append({"file": prefix + self.name + ".png", "width": W, "height": H, "pxPerUnit": self.ppu,
                        "pivot": {"x": round(px * self.ppu, 2), "y": round(H - py * self.ppu, 2)}})
        return out


def bez(p0, p1, p2, n=16):
    """Quadratic bezier points."""
    out = []
    for i in range(n + 1):
        t = i / n
        a, b, c = (1 - t) ** 2, 2 * (1 - t) * t, t * t
        out.append((a * p0[0] + b * p1[0] + c * p2[0], a * p0[1] + b * p1[1] + c * p2[1]))
    return out


def cbez(p0, p1, p2, p3, n=20):
    out = []
    for i in range(n + 1):
        t = i / n
        a, b, c, d = (1 - t) ** 3, 3 * (1 - t) ** 2 * t, 3 * (1 - t) * t * t, t ** 3
        out.append((a * p0[0] + b * p1[0] + c * p2[0] + d * p3[0], a * p0[1] + b * p1[1] + c * p2[1] + d * p3[1]))
    return out


def write_entries(path, entries):
    with open(path, 'w') as f:
        json.dump(entries, f, ensure_ascii=False, indent=1)
