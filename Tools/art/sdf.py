"""Tiny signed-distance-field raster kit used to draw every Colorfall UI sprite.

All shapes are described as SDFs in pixel units; coverage = clamp(0.5 - d, 0, 1) gives
smooth anti-aliased edges at any size. Images are float RGBA (premultiplied=False) numpy arrays.
"""
import numpy as np
from PIL import Image


def grid(w, h):
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    return xs + 0.5, ys + 0.5


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.x, self.y = grid(w, h)
        self.rgba = np.zeros((h, w, 4), np.float32)

    # --- compositing -----------------------------------------------------
    def fill(self, d, color, alpha=1.0, soft=1.0):
        """Composite a colour (rgb tuple 0..1 or HxWx3 array) where sdf d < 0."""
        a = np.clip(0.5 - d / soft, 0.0, 1.0) * alpha
        self.over(color, a)

    def over(self, color, a):
        c = np.asarray(color, np.float32)
        if c.ndim == 1:
            c = np.broadcast_to(c[:3], (self.h, self.w, 3))
        a = np.asarray(a, np.float32)
        if a.ndim == 0:
            a = np.full((self.h, self.w), float(a), np.float32)
        dst = self.rgba
        out_a = a + dst[..., 3] * (1 - a)
        safe = np.where(out_a > 1e-6, out_a, 1.0)
        out_rgb = (c * a[..., None] + dst[..., :3] * dst[..., 3:4] * (1 - a[..., None])) / safe[..., None]
        dst[..., :3] = out_rgb
        dst[..., 3] = out_a

    def erase(self, d, soft=1.0):
        a = np.clip(0.5 - d / soft, 0.0, 1.0)
        self.rgba[..., 3] *= (1 - a)

    def save(self, path):
        img = (np.clip(self.rgba, 0, 1) * 255 + 0.5).astype(np.uint8)
        Image.fromarray(img, "RGBA").save(path)

    def image(self):
        img = (np.clip(self.rgba, 0, 1) * 255 + 0.5).astype(np.uint8)
        return Image.fromarray(img, "RGBA")


# --- primitives (all return float32 arrays of signed distance in px) --------

def circle(c, cx, cy, r):
    return np.hypot(c.x - cx, c.y - cy) - r


def rbox(c, cx, cy, hw, hh, r):
    qx = np.abs(c.x - cx) - hw + r
    qy = np.abs(c.y - cy) - hh + r
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r


def segment(c, ax, ay, bx, by, r):
    px, py = c.x - ax, c.y - ay
    dx, dy = bx - ax, by - ay
    h = np.clip((px * dx + py * dy) / max(dx * dx + dy * dy, 1e-9), 0, 1)
    return np.hypot(px - dx * h, py - dy * h) - r


def polyline(c, pts, r):
    d = None
    for (ax, ay), (bx, by) in zip(pts[:-1], pts[1:]):
        s = segment(c, ax, ay, bx, by, r)
        d = s if d is None else np.minimum(d, s)
    return d


def polygon(c, pts):
    """Exact SDF of a simple polygon (Inigo Quilez)."""
    pts = np.asarray(pts, np.float32)
    n = len(pts)
    d = (c.x - pts[0, 0]) ** 2 + (c.y - pts[0, 1]) ** 2
    s = np.ones_like(d)
    j = n - 1
    for i in range(n):
        ex, ey = pts[j, 0] - pts[i, 0], pts[j, 1] - pts[i, 1]
        wx, wy = c.x - pts[i, 0], c.y - pts[i, 1]
        h = np.clip((wx * ex + wy * ey) / (ex * ex + ey * ey), 0, 1)
        bx, by = wx - ex * h, wy - ey * h
        d = np.minimum(d, bx * bx + by * by)
        c1 = c.y >= pts[i, 1]
        c2 = c.y < pts[j, 1]
        c3 = ex * wy > ey * wx
        flip = (c1 & c2 & c3) | (~c1 & ~c2 & ~c3)
        s = np.where(flip, -s, s)
        j = i
    return s * np.sqrt(d)


def ring(c, cx, cy, R, w):
    return np.abs(np.hypot(c.x - cx, c.y - cy) - R) - w


def arc(c, cx, cy, R, w, a0, a1):
    """Ring segment between angles a0..a1 (radians, y down screen space), with round caps."""
    ang = np.arctan2(c.y - cy, c.x - cx)
    span = (a1 - a0) % (2 * np.pi)
    rel = (ang - a0) % (2 * np.pi)
    inside = rel <= span
    d_ring = np.abs(np.hypot(c.x - cx, c.y - cy) - R) - w
    p0 = (cx + R * np.cos(a0), cy + R * np.sin(a0))
    p1 = (cx + R * np.cos(a1), cy + R * np.sin(a1))
    d_caps = np.minimum(np.hypot(c.x - p0[0], c.y - p0[1]), np.hypot(c.x - p1[0], c.y - p1[1])) - w
    return np.where(inside, d_ring, d_caps)


def star_pts(cx, cy, r0, r1, n=5, rot=-np.pi / 2):
    pts = []
    for i in range(n * 2):
        a = rot + np.pi * i / n
        r = r0 if i % 2 == 0 else r1
        pts.append((cx + np.cos(a) * r, cy + np.sin(a) * r))
    return pts


def reg_pts(cx, cy, r, n, rot=-np.pi / 2):
    return [(cx + np.cos(rot + 2 * np.pi * i / n) * r, cy + np.sin(rot + 2 * np.pi * i / n) * r) for i in range(n)]


def union(*ds):
    out = ds[0]
    for d in ds[1:]:
        out = np.minimum(out, d)
    return out


def sub(a, b):
    return np.maximum(a, -b)


def inter(a, b):
    return np.maximum(a, b)


def round_(d, r):
    return d - r


def hexrgb(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


def vgrad(c, top, bottom, y0=None, y1=None):
    y0 = 0 if y0 is None else y0
    y1 = c.h if y1 is None else y1
    t = np.clip((c.y - y0) / max(1e-6, (y1 - y0)), 0, 1)[..., None]
    top = np.asarray(top, np.float32)
    bottom = np.asarray(bottom, np.float32)
    return top * (1 - t) + bottom * t


def blur_alpha(img_rgba, radius):
    from PIL import ImageFilter
    im = Image.fromarray((np.clip(img_rgba, 0, 1) * 255).astype(np.uint8), "RGBA")
    return np.asarray(im.filter(ImageFilter.GaussianBlur(radius)), np.float32) / 255.0
