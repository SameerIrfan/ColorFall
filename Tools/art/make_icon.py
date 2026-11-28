"""App icon (legacy + adaptive layers), Play Store icon and feature graphic for Colorfall.

Design: a porcelain-and-brass glass flask, half full of liquid that swirls from Cyan through
Magenta to Yellow, with a single drop falling into it - "Colorfall".
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

sys.path.insert(0, os.path.dirname(__file__))
from sdf import *  # noqa

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Colorfall", "Art", "Icon")
STORE = os.path.join(ROOT, "Docs", "store-listing")
os.makedirs(OUT, exist_ok=True)
os.makedirs(STORE, exist_ok=True)

CYAN, MAGENTA, YELLOW = hexrgb("#27DDE0"), hexrgb("#E84DAB"), hexrgb("#F3D64E")
GREEN, BLUE, VIOLET = hexrgb("#79D58B"), hexrgb("#638DE8"), hexrgb("#A68AE9")
BRASS, BRASS_L, BRASS_D = hexrgb("#B68A50"), hexrgb("#D9B77A"), hexrgb("#8E6A3B")
PAPER, CREAM = hexrgb("#FBF8F2"), hexrgb("#E6DCC9")
INK = hexrgb("#2F3648")


def background(S):
    c = Canvas(S, S)
    t = np.clip(c.y / S, 0, 1)[..., None]
    top = np.array(hexrgb("#8FBCCB"))
    bot = np.array(hexrgb("#F4E6CF"))
    col = top * (1 - t) + bot * t
    r = np.hypot(c.x - S * 0.5, c.y - S * 0.56) / S
    glow = np.clip(1 - r * 1.7, 0, 1)[..., None] ** 1.6
    col = col * (1 - glow * 0.5) + np.array([1.0, 0.98, 0.93]) * glow * 0.5
    c.over(col, 1.0)
    return c


def flask(c, S, cx, cy, R):
    """Draw the flask on canvas c, centred at (cx, cy) with body radius R (all px)."""
    k = R / 300.0
    # soft shadow on the porcelain base
    sh = Canvas(c.w, c.h)
    sh.fill(rbox(sh, cx, cy + R * 1.0, R * 0.95, R * 0.12, R * 0.12), (0, 0, 0))
    sh.rgba = blur_alpha(sh.rgba, 18 * k)
    c.over((0.2, 0.15, 0.1), sh.rgba[..., 3] * 0.35)
    # porcelain base disc
    base = rbox(c, cx, cy + R * 0.92, R * 0.78, R * 0.14, R * 0.14)
    c.fill(base, vgrad(c, PAPER, CREAM, cy + R * 0.8, cy + R * 1.06))
    c.fill(np.abs(base + 10 * k) - 3 * k, BRASS_L, 0.9)

    body = circle(c, cx, cy, R)
    neck = rbox(c, cx, cy - R * 1.05, R * 0.26, R * 0.5, R * 0.1)
    glass = union(body, neck)
    # liquid: lower part of the sphere, swirling colours
    level = cy - R * 0.05
    liquid = inter(circle(c, cx, cy, R * 0.9), (level - c.y))
    ang = np.arctan2(c.y - cy, c.x - cx)
    rr = np.hypot(c.x - cx, c.y - cy) / R
    swirl = (ang / (2 * np.pi) + rr * 0.55 + 0.25) % 1.0
    stops = np.array([CYAN, BLUE, VIOLET, MAGENTA, YELLOW, GREEN, CYAN])
    seg = swirl * (len(stops) - 1)
    i0 = np.clip(seg.astype(int), 0, len(stops) - 2)
    tt = (seg - i0)[..., None]
    col = stops[i0] * (1 - tt) + stops[i0 + 1] * tt
    shade = np.clip(1.08 - (c.y - level) / (R * 1.6), 0.7, 1.1)[..., None]
    c.fill(glass + 0, (0.86, 0.94, 0.98), 0.35)  # glass body tint
    c.fill(liquid, col * shade)
    # liquid surface highlight
    surf = inter(np.abs(c.y - level) - 6 * k, circle(c, cx, cy, R * 0.86))
    c.fill(surf, (1, 1, 1), 0.55)
    # glass outline + rim light
    c.fill(np.abs(glass) - 7 * k, hexrgb("#7FA6B8"), 0.75)
    c.fill(np.abs(glass + 10 * k) - 3 * k, (1, 1, 1), 0.55)
    # big window highlight
    hl = inter(circle(c, cx - R * 0.35, cy - R * 0.32, R * 0.42), -circle(c, cx - R * 0.22, cy - R * 0.2, R * 0.42))
    c.fill(hl, (1, 1, 1), 0.75)
    c.fill(circle(c, cx + R * 0.5, cy + R * 0.38, R * 0.06), (1, 1, 1), 0.6)
    # brass collar at the neck
    collar = rbox(c, cx, cy - R * 1.42, R * 0.36, R * 0.11, R * 0.05)
    c.fill(collar, vgrad(c, BRASS_L, BRASS_D, cy - R * 1.53, cy - R * 1.31))
    c.fill(rbox(c, cx, cy - R * 1.46, R * 0.3, R * 0.025, R * 0.02), (1, 0.95, 0.8), 0.6)
    # the falling drop
    dy = cy - R * 2.02
    drop = union(circle(c, cx, dy + R * 0.13, R * 0.17), polygon(c, [(cx, dy - R * 0.25), (cx + R * 0.15, dy + R * 0.06), (cx - R * 0.15, dy + R * 0.06)]) - 2 * k)
    c.fill(drop + 5 * k, (1, 1, 1), 0.85)
    c.fill(drop, vgrad(c, hexrgb("#F58BC7"), MAGENTA, dy - R * 0.25, dy + R * 0.3))
    c.fill(circle(c, cx - R * 0.06, dy + R * 0.07, R * 0.05), (1, 1, 1), 0.8)


def icon_full(S=1024):
    c = background(S)
    flask(c, S, S * 0.5, S * 0.63, S * 0.235)
    return c


def save(c, path, size=None):
    im = c.image()
    if size:
        im = im.resize((size, size), Image.LANCZOS)
    im.save(path)


if __name__ == "__main__":
    full = icon_full(1024)
    save(full, os.path.join(OUT, "icon_legacy.png"))
    # Round legacy icon (masked)
    im = full.image()
    mask = Image.new("L", im.size, 0)
    ImageDraw.Draw(mask).ellipse((0, 0, im.size[0] - 1, im.size[1] - 1), fill=255)
    rnd = Image.new("RGBA", im.size, (0, 0, 0, 0))
    rnd.paste(im, (0, 0), mask)
    rnd.save(os.path.join(OUT, "icon_round.png"))
    # Adaptive: 432dp layers drawn at 1024; foreground kept inside the central 66% safe zone
    bg = background(1024)
    save(bg, os.path.join(OUT, "icon_adaptive_bg.png"))
    fg = Canvas(1024, 1024)
    flask(fg, 1024, 512, 590, 1024 * 0.17)
    save(fg, os.path.join(OUT, "icon_adaptive_fg.png"))
    # Play Store icon 512x512 (no transparency)
    full.image().convert("RGB").resize((512, 512), Image.LANCZOS).save(os.path.join(STORE, "play_icon_512.png"))

    # Feature graphic 1024x500
    W, H = 1024, 500
    fgc = Canvas(W, H)
    t = np.clip(fgc.x / W, 0, 1)[..., None]
    col = np.array(hexrgb("#9CC6D3")) * (1 - t) + np.array(hexrgb("#F5E4C8")) * t
    fgc.over(col, 1.0)
    flask(fgc, H, W * 0.86, H * 0.62, H * 0.2)
    img = fgc.image().convert("RGB")
    logo = Image.open(os.path.join(ROOT, "Assets", "_Colorfall", "Resources", "UI", "logo.png"))
    logo.thumbnail((560, 200))
    img.paste(logo, (70, 120), logo)
    d = ImageDraw.Draw(img)
    f = ImageFont.truetype(os.path.join(ROOT, "Assets", "_Colorfall", "Resources", "Fonts", "Fraunces-SemiBold.ttf"), 36)
    d.text((96, 330), "Connect the flow. Create the colour.", font=f, fill=tuple(int(v * 255) for v in INK))
    img.save(os.path.join(STORE, "feature_graphic_1024x500.png"))
    print("icons written")
