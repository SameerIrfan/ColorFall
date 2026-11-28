"""Generates every Colorfall UI sprite into Assets/_Colorfall/Resources/UI.

Design language ("Luminous Ceramic UI"):
  * porcelain cards with a hairline brass inlay and soft shadows
  * buttons = brass rim + tinted glossy body + white gloss overlay (three stacked sprites)
  * icons are single-colour glyphs with rounded strokes (tinted in Unity)
Run:  python Tools/art/make_ui.py
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

sys.path.insert(0, os.path.dirname(__file__))
from sdf import *  # noqa

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Colorfall", "Resources", "UI")
FONTS = os.path.join(ROOT, "Assets", "_Colorfall", "Resources", "Fonts")
os.makedirs(OUT, exist_ok=True)

INK = hexrgb("#2F3648")
PAPER = hexrgb("#FBF8F2")
PORCELAIN = hexrgb("#F0EDE5")
CREAM = hexrgb("#E6DCC9")
BRASS = hexrgb("#B68A50")
BRASS_L = hexrgb("#D9B77A")
BRASS_D = hexrgb("#8E6A3B")
GLASS = hexrgb("#D6EEF5")
GLASS_EDGE = hexrgb("#7FA6B8")
WHITE = (1.0, 1.0, 1.0)

slices = {}


def save(c, name, border=None):
    c.save(os.path.join(OUT, name + ".png"))
    if border is not None:
        slices[name] = border


# ---------------------------------------------------------------- panels

def panel():
    S, R = 192, 60
    c = Canvas(S, S)
    d = rbox(c, S / 2, S / 2, S / 2 - 2, S / 2 - 2, R)
    body = vgrad(c, PAPER, np.array(PORCELAIN) * 0.985)
    c.fill(d, body)
    # hairline brass inlay
    inlay = np.abs(rbox(c, S / 2, S / 2, S / 2 - 14, S / 2 - 14, R - 12)) - 1.1
    c.fill(inlay, BRASS_L, 0.9)
    save(c, "panel", 70)

    c = Canvas(S, S)
    c.fill(rbox(c, S / 2, S / 2, S / 2 - 2, S / 2 - 2, R), vgrad(c, PAPER, PORCELAIN))
    save(c, "card", 70)

    c = Canvas(S, S)
    c.fill(rbox(c, S / 2, S / 2, S / 2 - 2, S / 2 - 2, R), WHITE)
    save(c, "rounded", 70)

    c = Canvas(96, 96)
    c.fill(rbox(c, 48, 48, 46, 46, 22), WHITE)
    save(c, "rounded_small", 32)

    # Soft shadow (9-sliced, black)
    S2 = 256
    c = Canvas(S2, S2)
    c.fill(rbox(c, S2 / 2, S2 / 2, S2 / 2 - 48, S2 / 2 - 48, 56), (0, 0, 0))
    c.rgba = blur_alpha(c.rgba, 18)
    c.rgba[..., :3] = 0
    save(c, "shadow", 110)


# ---------------------------------------------------------------- buttons

def pill_set():
    W, H = 256, 144
    R = H / 2 - 4
    c = Canvas(W, H)
    c.fill(rbox(c, W / 2, H / 2, W / 2 - 4, H / 2 - 4, R), WHITE)
    save(c, "pill_rim", 68)

    c = Canvas(W, H)
    d = rbox(c, W / 2, H / 2, W / 2 - 11, H / 2 - 11, R - 7)
    g = vgrad(c, (1, 1, 1), (0.78, 0.78, 0.8), 10, H - 10)
    c.fill(d, g)
    # inner bottom shade
    c.fill(rbox(c, W / 2, H / 2 + 22, W / 2 - 16, H / 2 - 30, R - 20), (0.70, 0.70, 0.72), 0.35, soft=10)
    save(c, "pill_body", 68)

    c = Canvas(W, H)
    hl = rbox(c, W / 2, H / 2 - 22, W / 2 - 30, 14, 14)
    c.fill(hl, WHITE, 0.55, soft=3)
    c.fill(circle(c, 46, 40, 6), WHITE, 0.8)
    save(c, "pill_gloss", 68)


def circle_set():
    S = 192
    c = Canvas(S, S)
    c.fill(circle(c, S / 2, S / 2, S / 2 - 3), WHITE)
    save(c, "circle_rim")

    c = Canvas(S, S)
    g = vgrad(c, (1, 1, 1), (0.76, 0.76, 0.78), 12, S - 12)
    c.fill(circle(c, S / 2, S / 2, S / 2 - 13), g)
    c.fill(circle(c, S / 2, S / 2 + 26, S / 2 - 40), (0.7, 0.7, 0.72), 0.3, soft=14)
    save(c, "circle_body")

    c = Canvas(S, S)
    hl = inter(circle(c, S / 2, S / 2, S / 2 - 22), circle(c, S / 2, S / 2 + 46, S / 2 - 6) * -1)
    c.fill(hl, WHITE, 0.45, soft=3)
    c.fill(circle(c, 58, 52, 9), WHITE, 0.85)
    save(c, "circle_gloss")

    c = Canvas(S, S)
    c.fill(circle(c, S / 2, S / 2, S / 2 - 3), WHITE)
    save(c, "circle")

    c = Canvas(S, S)
    c.fill(ring(c, S / 2, S / 2, S / 2 - 12, 7), WHITE)
    save(c, "ring")

    # radial glow
    c = Canvas(256, 256)
    r = np.hypot(c.x - 128, c.y - 128) / 128
    a = np.clip(1 - r, 0, 1) ** 2.2
    c.over(WHITE, a)
    save(c, "glow")

    # soft dot for particles in UI
    c = Canvas(64, 64)
    r = np.hypot(c.x - 32, c.y - 32) / 32
    c.over(WHITE, np.clip(1 - r, 0, 1) ** 1.5)
    save(c, "softdot")


# ---------------------------------------------------------------- icons (white, tinted in Unity)

def icon(name, draw, size=128):
    c = Canvas(size, size)
    d = draw(c, size / 128.0)
    c.fill(d, WHITE)
    save(c, "icon_" + name)


def ic_play(c, k):
    pts = [(46 * k, 30 * k), (100 * k, 64 * k), (46 * k, 98 * k)]
    return polygon(c, pts) - 8 * k


def ic_pause(c, k):
    return union(rbox(c, 46 * k, 64 * k, 11 * k, 32 * k, 8 * k), rbox(c, 82 * k, 64 * k, 11 * k, 32 * k, 8 * k))


def ic_back(c, k):
    return polyline(c, [(76 * k, 30 * k), (44 * k, 64 * k), (76 * k, 98 * k)], 10 * k)


def ic_next(c, k):
    return polyline(c, [(52 * k, 30 * k), (84 * k, 64 * k), (52 * k, 98 * k)], 10 * k)


def ic_close(c, k):
    return union(segment(c, 38 * k, 38 * k, 90 * k, 90 * k, 10 * k), segment(c, 90 * k, 38 * k, 38 * k, 90 * k, 10 * k))


def ic_check(c, k):
    return polyline(c, [(32 * k, 66 * k), (54 * k, 88 * k), (96 * k, 40 * k)], 11 * k)


def ic_home(c, k):
    roof = polyline(c, [(24 * k, 62 * k), (64 * k, 26 * k), (104 * k, 62 * k)], 9 * k)
    body = rbox(c, 64 * k, 80 * k, 28 * k, 26 * k, 8 * k)
    door = rbox(c, 64 * k, 92 * k, 9 * k, 16 * k, 4 * k)
    return union(roof, sub(body, door))


def ic_reset(c, k):
    a = arc(c, 64 * k, 66 * k, 32 * k, 8.5 * k, np.radians(-50), np.radians(230))
    tip = polygon(c, [(62 * k, 14 * k), (90 * k, 34 * k), (60 * k, 50 * k)]) - 3 * k
    return union(a, tip)


def ic_hint(c, k):
    # a liquid drop with a sparkle: Colorfall's own "hint" mark
    drop = union(circle(c, 56 * k, 76 * k, 26 * k), polygon(c, [(56 * k, 22 * k), (79 * k, 64 * k), (33 * k, 64 * k)]) - 2 * k)
    shine = circle(c, 47 * k, 80 * k, 7 * k)
    sp = polygon(c, star_pts(96 * k, 34 * k, 18 * k, 5 * k, 4, -np.pi / 2))
    return union(sub(drop, shine), sp)


def ic_gear(c, k):
    outer = polygon(c, gear_pts(64 * k, 64 * k, 46 * k, 36 * k, 8)) - 2 * k
    return sub(outer, circle(c, 64 * k, 64 * k, 15 * k))


def gear_pts(cx, cy, r0, r1, teeth):
    pts = []
    steps = teeth * 8
    for i in range(steps):
        u = i / steps
        a = u * 2 * np.pi
        ph = (u * teeth) % 1.0
        r = r0 if 0.1 < ph < 0.5 else r1
        pts.append((cx + np.cos(a) * r, cy + np.sin(a) * r))
    return pts


def ic_store(c, k):
    bag = rbox(c, 64 * k, 76 * k, 36 * k, 32 * k, 10 * k)
    handle = arc(c, 64 * k, 46 * k, 18 * k, 6 * k, np.radians(180), np.radians(360))
    return union(bag, handle)


def ic_lock(c, k):
    body = rbox(c, 64 * k, 80 * k, 34 * k, 28 * k, 9 * k)
    shackle = arc(c, 64 * k, 52 * k, 20 * k, 7 * k, np.radians(180), np.radians(360))
    legs = union(rbox(c, 44 * k, 56 * k, 7 * k, 8 * k, 2 * k), rbox(c, 84 * k, 56 * k, 7 * k, 8 * k, 2 * k))
    hole = union(circle(c, 64 * k, 76 * k, 7 * k), rbox(c, 64 * k, 88 * k, 3.5 * k, 9 * k, 2 * k))
    return sub(union(body, shackle, legs), hole)


def ic_star(c, k):
    return polygon(c, star_pts(64 * k, 68 * k, 54 * k, 24 * k)) - 5 * k


def ic_star_outline(c, k):
    s = polygon(c, star_pts(64 * k, 68 * k, 54 * k, 24 * k)) - 5 * k
    return np.abs(s + 6 * k) - 6 * k


def ic_video(c, k):
    body = rbox(c, 54 * k, 64 * k, 36 * k, 28 * k, 9 * k)
    lens = polygon(c, [(92 * k, 54 * k), (114 * k, 40 * k), (114 * k, 88 * k), (92 * k, 74 * k)]) - 3 * k
    tri = polygon(c, [(46 * k, 50 * k), (68 * k, 64 * k), (46 * k, 78 * k)]) - 2 * k
    return sub(union(body, lens), tri)


def ic_music(c, k):
    stem = union(rbox(c, 50 * k, 56 * k, 5 * k, 32 * k, 3 * k), rbox(c, 94 * k, 48 * k, 5 * k, 30 * k, 3 * k))
    beam = polygon(c, [(45 * k, 24 * k), (99 * k, 14 * k), (99 * k, 30 * k), (45 * k, 40 * k)])
    heads = union(circle(c, 40 * k, 90 * k, 14 * k), circle(c, 84 * k, 80 * k, 14 * k))
    return union(stem, beam, heads)


def ic_sound(c, k):
    spk = polygon(c, [(22 * k, 50 * k), (42 * k, 50 * k), (66 * k, 28 * k), (66 * k, 100 * k), (42 * k, 78 * k), (22 * k, 78 * k)]) - 4 * k
    w1 = arc(c, 66 * k, 64 * k, 20 * k, 5 * k, np.radians(-45), np.radians(45))
    w2 = arc(c, 66 * k, 64 * k, 38 * k, 5 * k, np.radians(-48), np.radians(48))
    return union(spk, w1, w2)


def ic_vibrate(c, k):
    phone = sub(rbox(c, 64 * k, 64 * k, 22 * k, 38 * k, 8 * k), rbox(c, 64 * k, 62 * k, 14 * k, 26 * k, 3 * k))
    l = union(segment(c, 22 * k, 46 * k, 22 * k, 82 * k, 5 * k), segment(c, 106 * k, 46 * k, 106 * k, 82 * k, 5 * k))
    return union(phone, l)


def ic_eye(c, k):
    lens = inter(circle(c, 64 * k, 100 * k, 62 * k), circle(c, 64 * k, 28 * k, 62 * k))
    outline = np.abs(lens + 0) - 6 * k
    pupil = circle(c, 64 * k, 64 * k, 15 * k)
    return union(outline, pupil)


def ic_shield(c, k):
    s = polygon(c, [(64 * k, 18 * k), (102 * k, 32 * k), (98 * k, 72 * k), (64 * k, 108 * k), (30 * k, 72 * k), (26 * k, 32 * k)]) - 3 * k
    tick = polyline(c, [(48 * k, 62 * k), (60 * k, 74 * k), (82 * k, 50 * k)], 6 * k)
    return sub(s, tick)


def ic_restore(c, k):
    a = arc(c, 64 * k, 64 * k, 34 * k, 7 * k, np.radians(200), np.radians(510 - 360 + 360) % (2 * np.pi))
    tip = polygon(c, [(22 * k, 44 * k), (44 * k, 30 * k), (46 * k, 60 * k)]) - 2 * k
    return union(arc(c, 64 * k, 64 * k, 34 * k, 7 * k, np.radians(210), np.radians(150)), tip)


def ic_info(c, k):
    return union(circle(c, 64 * k, 34 * k, 10 * k), rbox(c, 64 * k, 78 * k, 9 * k, 28 * k, 5 * k))


def ic_levels(c, k):
    return union(*[rbox(c, (42 + 44 * i) * k, (42 + 44 * j) * k, 17 * k, 17 * k, 6 * k) for i in range(2) for j in range(2)])


def ic_fast(c, k):
    return union(polygon(c, [(24 * k, 34 * k), (64 * k, 64 * k), (24 * k, 94 * k)]) - 5 * k,
                 polygon(c, [(64 * k, 34 * k), (104 * k, 64 * k), (64 * k, 94 * k)]) - 5 * k)


def ic_gift(c, k):
    box = rbox(c, 64 * k, 80 * k, 38 * k, 28 * k, 6 * k)
    lid = rbox(c, 64 * k, 46 * k, 44 * k, 10 * k, 5 * k)
    gap = union(rbox(c, 64 * k, 76 * k, 4 * k, 40 * k, 1 * k))
    bows = union(circle(c, 50 * k, 28 * k, 11 * k), circle(c, 78 * k, 28 * k, 11 * k))
    return union(sub(union(box, lid), gap), sub(bows, union(circle(c, 50 * k, 28 * k, 4 * k), circle(c, 78 * k, 28 * k, 4 * k))))


def ic_plus(c, k):
    return union(rbox(c, 64 * k, 64 * k, 36 * k, 9 * k, 6 * k), rbox(c, 64 * k, 64 * k, 9 * k, 36 * k, 6 * k))


def ic_drop(c, k):
    return union(circle(c, 64 * k, 76 * k, 30 * k), polygon(c, [(64 * k, 14 * k), (90 * k, 62 * k), (38 * k, 62 * k)]) - 2 * k)


def ic_rotate(c, k):
    a = arc(c, 64 * k, 64 * k, 32 * k, 7 * k, np.radians(-80), np.radians(170))
    tip = polygon(c, [(30 * k, 84 * k), (20 * k, 54 * k), (48 * k, 66 * k)]) - 2 * k
    return union(a, tip)


def ic_trophy(c, k):
    cup = inter(circle(c, 64 * k, 38 * k, 36 * k), rbox(c, 64 * k, 52 * k, 40 * k, 30 * k, 2 * k))
    stem = rbox(c, 64 * k, 84 * k, 6 * k, 12 * k, 2 * k)
    base = rbox(c, 64 * k, 102 * k, 26 * k, 7 * k, 4 * k)
    handles = union(arc(c, 30 * k, 46 * k, 12 * k, 5 * k, np.radians(90), np.radians(270)), arc(c, 98 * k, 46 * k, 12 * k, 5 * k, np.radians(-90), np.radians(90)))
    return union(cup, stem, base, handles)


def ic_games(c, k):
    body = union(rbox(c, 64 * k, 60 * k, 46 * k, 22 * k, 20 * k), circle(c, 32 * k, 80 * k, 19 * k), circle(c, 96 * k, 80 * k, 19 * k))
    dpad = union(rbox(c, 38 * k, 62 * k, 12 * k, 4 * k, 1.5 * k), rbox(c, 38 * k, 62 * k, 4 * k, 12 * k, 1.5 * k))
    btns = union(circle(c, 86 * k, 56 * k, 6 * k), circle(c, 98 * k, 68 * k, 6 * k))
    return sub(body, union(dpad, btns))


def ic_podium(c, k):
    return union(rbox(c, 38 * k, 88 * k, 14 * k, 18 * k, 3 * k), rbox(c, 64 * k, 76 * k, 14 * k, 30 * k, 3 * k),
                 rbox(c, 90 * k, 96 * k, 14 * k, 10 * k, 3 * k), polygon(c, star_pts(64 * k, 30 * k, 16 * k, 7 * k)))


def ic_cloud(c, k):
    return union(circle(c, 46 * k, 72 * k, 20 * k), circle(c, 70 * k, 60 * k, 27 * k), circle(c, 92 * k, 76 * k, 17 * k),
                 rbox(c, 68 * k, 84 * k, 40 * k, 12 * k, 11 * k))


ICONS = {
    "play": ic_play, "pause": ic_pause, "back": ic_back, "next": ic_next, "close": ic_close, "check": ic_check,
    "home": ic_home, "reset": ic_reset, "hint": ic_hint, "settings": ic_gear, "store": ic_store, "lock": ic_lock,
    "star": ic_star, "star_outline": ic_star_outline, "video": ic_video, "music": ic_music, "sound": ic_sound,
    "vibrate": ic_vibrate, "eye": ic_eye, "shield": ic_shield, "restore": ic_restore, "info": ic_info,
    "levels": ic_levels, "fast": ic_fast, "gift": ic_gift, "plus": ic_plus, "drop": ic_drop, "rotate": ic_rotate,
    "trophy": ic_trophy, "games": ic_games, "podium": ic_podium, "cloud": ic_cloud,
}


# ---------------------------------------------------------------- coloured art

def coin():
    S = 128
    c = Canvas(S, S)
    c.fill(circle(c, 64, 66, 58), BRASS_D)
    c.fill(circle(c, 64, 62, 58), vgrad(c, BRASS_L, BRASS, 6, 120))
    c.fill(ring(c, 64, 62, 46, 3), BRASS_D, 0.55)
    drop = union(circle(c, 64, 70, 18), polygon(c, [(64, 32), (80, 60), (48, 60)]) - 1)
    c.fill(drop + 0, BRASS_D, 0.7)
    c.fill(drop + 2.5, vgrad(c, (1, 0.96, 0.82), BRASS_L, 30, 90))
    c.fill(circle(c, 40, 36, 9), WHITE, 0.55)
    save(c, "coin")


def hint_token():
    S = 128
    c = Canvas(S, S)
    c.fill(circle(c, 64, 66, 56), hexrgb("#1F9EA3"))
    c.fill(circle(c, 64, 62, 56), vgrad(c, hexrgb("#7EF0EE"), hexrgb("#27DDE0"), 8, 118))
    c.fill(ring(c, 64, 62, 56, 4), BRASS_L)
    d = ic_hint(c, 0.72)
    # shift: draw hint glyph centred
    c2 = Canvas(S, S)
    c2.x = c.x - 18
    c2.y = c.y - 16
    c.fill(ic_hint(c2, 0.72), WHITE)
    c.fill(circle(c, 42, 38, 8), WHITE, 0.5)
    save(c, "hint_token")


def glass_tube(c, d_core, k=1.0):
    """Paint a glass tube given the SDF of its centre-line shape (already inflated to tube radius)."""
    c.fill(d_core + 4 * k, GLASS_EDGE, 0.85)
    c.fill(d_core, GLASS, 0.95)


def piece_icons():
    S = 192
    M = S / 2
    r = 22
    E = 86  # arm end distance from centre

    def arms(c, dirs, hub=(M, M)):
        d = None
        for dx, dy in dirs:
            s = segment(c, hub[0], hub[1], M + dx * E, M + dy * E, r)
            d = s if d is None else np.minimum(d, s)
        return d

    def collars(c, dirs):
        for dx, dy in dirs:
            cx, cy = M + dx * (E - 10), M + dy * (E - 10)
            hw, hh = (7, r + 6) if dx != 0 else (r + 6, 7)
            c.fill(rbox(c, cx, cy, hw, hh, 3), vgrad(c, BRASS_L, BRASS))

    def highlight(c, dirs):
        for dx, dy in dirs:
            ox, oy = (-dy * 9, dx * 9)
            if dx == 0:
                ox, oy = (-9, 0)
            else:
                ox, oy = (0, -9)
            c.fill(segment(c, M + ox + dx * 20, M + oy + dy * 20, M + ox + dx * (E - 22), M + oy + dy * (E - 22), 3.5), WHITE, 0.8)

    N, Ee, Ss, W = (0, -1), (1, 0), (0, 1), (-1, 0)

    def make(name, dirs, hub_r=0, extra=None):
        c = Canvas(S, S)
        d = arms(c, dirs)
        if hub_r:
            d = np.minimum(d, circle(c, M, M, hub_r))
        glass_tube(c, d)
        highlight(c, dirs)
        if hub_r:
            c.fill(circle(c, M - hub_r * 0.35, M - hub_r * 0.35, hub_r * 0.25), WHITE, 0.7)
        collars(c, dirs)
        if extra:
            extra(c)
        save(c, "piece_" + name)

    make("straight", [N, Ss])

    # corner: quarter arc
    c = Canvas(S, S)
    d = arc(c, M + E, M - E, E, r, np.radians(90), np.radians(180))
    glass_tube(c, d)
    c.fill(arc(c, M + E, M - E, E - 9, 3.5, np.radians(100), np.radians(170)), WHITE, 0.8)
    c.fill(rbox(c, M, M - E + 10, r + 6, 7, 3), vgrad(c, BRASS_L, BRASS))
    c.fill(rbox(c, M + E - 10, M, 7, r + 6, 3), vgrad(c, BRASS_L, BRASS))
    save(c, "piece_corner")

    make("tee", [N, Ee, W], hub_r=34)
    make("cross", [N, Ee, Ss, W], hub_r=34)

    def arrows_split(c):
        for (ax, ay, bx, by) in [(M, M + 74, M, M + 44), (M + 44, M, M + 74, M), (M - 44, M, M - 74, M)]:
            dx, dy = bx - ax, by - ay
            L = np.hypot(dx, dy)
            ux, uy = dx / L, dy / L
            tip = (bx, by)
            c.fill(polygon(c, [(tip[0] + ux * 6, tip[1] + uy * 6), (tip[0] - ux * 14 - uy * 11, tip[1] - uy * 14 + ux * 11), (tip[0] - ux * 14 + uy * 11, tip[1] - uy * 14 - ux * 11)]) - 1, INK, 0.75)

    def split_extra(c):
        c.fill(ring(c, M, M, 34, 3), BRASS)
        arrows_split(c)

    make("splitter", [Ee, Ss, W], hub_r=34, extra=split_extra)

    def mixer_extra(c):
        c.fill(ring(c, M, M, 50, 4), BRASS)
        # swirl of two colours
        c.fill(arc(c, M, M, 22, 6, np.radians(200), np.radians(20)), hexrgb("#27DDE0"))
        c.fill(arc(c, M, M, 22, 6, np.radians(20), np.radians(200)), hexrgb("#F3D64E"))
        c.fill(circle(c, M, M, 8), hexrgb("#79D58B"))

    make("mixer", [N, Ee, W], hub_r=50, extra=mixer_extra)

    c = Canvas(S, S)
    d = np.minimum(arms(c, [N, Ee, Ss, W]), rbox(c, M, M, 54, 54, 22))
    glass_tube(c, d)
    c.fill(rbox(c, M, M, 44, 44, 16), hexrgb("#BFE3EE"), 0.6)
    for yy in (M - 16, M + 4, M + 24):
        c.fill(rbox(c, M, yy, 40, 1.6, 1), BRASS, 0.8)
    c.fill(ring(c, M, M, 1, 0) + 999, WHITE)  # no-op keeps layout explicit
    c.fill(np.abs(rbox(c, M, M, 54, 54, 22)) - 3, BRASS)
    for dx, dy in [N, Ee, Ss, W]:
        cx, cy = M + dx * (E - 10), M + dy * (E - 10)
        hw, hh = (7, r + 6) if dx != 0 else (r + 6, 7)
        c.fill(rbox(c, cx, cy, hw, hh, 3), vgrad(c, BRASS_L, BRASS))
    save(c, "piece_reservoir")


def logo():
    """'Colorfall' wordmark: Fraunces letters glazed in the liquid palette with porcelain outline."""
    font = ImageFont.truetype(os.path.join(FONTS, "Fraunces-SemiBold.ttf"), 300)
    text = "Colorfall"
    tmp = Image.new("L", (1800, 500), 0)
    ImageDraw.Draw(tmp).text((40, 30), text, font=font, fill=255)
    bbox = tmp.getbbox()
    pad = 40
    mask = tmp.crop((bbox[0] - pad, bbox[1] - pad, bbox[2] + pad, bbox[3] + pad))
    W, H = mask.size
    m = np.asarray(mask, np.float32) / 255.0
    # per-letter colours along x
    stops = [hexrgb(h) for h in ("#27DDE0", "#638DE8", "#A68AE9", "#E84DAB", "#E66B62", "#F3D64E", "#79D58B")]
    xs = np.linspace(0, 1, W)
    seg = xs * (len(stops) - 1)
    i0 = np.clip(seg.astype(int), 0, len(stops) - 2)
    t = (seg - i0)[:, None]
    cols = np.array(stops)[i0] * (1 - t) + np.array(stops)[i0 + 1] * t
    grad = np.broadcast_to(cols[None, :, :], (H, W, 3)).copy()
    # vertical glaze: lighter top, deeper bottom
    vy = np.linspace(0, 1, H)[:, None, None]
    grad = grad * (1.12 - 0.3 * vy) + 0.06 * (1 - vy)
    outline = np.asarray(mask.filter(ImageFilter.MaxFilter(17)), np.float32) / 255.0
    shadow = np.asarray(mask.filter(ImageFilter.MaxFilter(17)).filter(ImageFilter.GaussianBlur(10)), np.float32) / 255.0
    out = np.zeros((H, W, 4), np.float32)

    def over(rgb, a):
        a = a[..., None]
        out[..., :3] = rgb * a + out[..., :3] * (1 - a)
        out[..., 3:4] = a + out[..., 3:4] * (1 - a)

    sh = np.roll(shadow, 10, axis=0) * 0.35
    over(np.zeros((H, W, 3)) + np.array(INK), sh)
    over(np.zeros((H, W, 3)) + np.array(PAPER), outline)
    over(np.zeros((H, W, 3)) + np.array(BRASS_L), np.clip(outline - np.asarray(mask.filter(ImageFilter.MaxFilter(11)), np.float32) / 255.0, 0, 1) * 0.9)
    over(np.clip(grad, 0, 1), m)
    # glossy highlight on upper half of the letters
    hl = m * np.clip(1 - vy[..., 0] * 2.4, 0, 1) * 0.35
    over(np.ones((H, W, 3)), hl)
    Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "logo.png"))


def flourish():
    W, H = 512, 48
    c = Canvas(W, H)
    left = polygon(c, [(20, 24), (230, 21), (236, 24), (230, 27)])
    right = polygon(c, [(W - 20, 24), (W - 230, 21), (W - 236, 24), (W - 230, 27)])
    dia = polygon(c, [(W / 2, 8), (W / 2 + 16, 24), (W / 2, 40), (W / 2 - 16, 24)])
    c.fill(union(left, right), BRASS)
    c.fill(dia, BRASS_L)
    c.fill(circle(c, W / 2 - 28, 24, 4), BRASS)
    c.fill(circle(c, W / 2 + 28, 24, 4), BRASS)
    save(c, "flourish")


def symbols():
    """Colour-blind symbols for UI (white, tinted)."""
    shapes = {
        "circle": lambda c: circle(c, 64, 64, 40),
        "triangle": lambda c: polygon(c, reg_pts(64, 70, 48, 3)) - 4,
        "square": lambda c: rbox(c, 64, 64, 36, 36, 6),
        "diamond": lambda c: polygon(c, reg_pts(64, 64, 48, 4)) - 3,
        "plus": lambda c: union(rbox(c, 64, 64, 42, 14, 5), rbox(c, 64, 64, 14, 42, 5)),
        "hexagon": lambda c: polygon(c, reg_pts(64, 64, 44, 6)) - 2,
        "star": lambda c: polygon(c, star_pts(64, 68, 48, 21)) - 3,
        "drop": lambda c: union(circle(c, 64, 78, 32), polygon(c, [(64, 14), (92, 66), (36, 66)]) - 2),
    }
    for n, f in shapes.items():
        c = Canvas(128, 128)
        c.fill(f(c), WHITE)
        save(c, "sym_" + n)


def node():
    """Level-map medallion: porcelain disc with brass rim (coloured, not tinted)."""
    S = 192
    c = Canvas(S, S)
    c.fill(circle(c, S / 2, S / 2 + 6, S / 2 - 6), (0.55, 0.45, 0.32), 0.45, soft=6)
    c.fill(circle(c, S / 2, S / 2, S / 2 - 8), vgrad(c, BRASS_L, BRASS_D, 8, S - 8))
    c.fill(circle(c, S / 2, S / 2, S / 2 - 20), vgrad(c, PAPER, CREAM, 20, S - 20))
    c.fill(ring(c, S / 2, S / 2, S / 2 - 30, 1.5), BRASS_L, 0.9)
    c.fill(circle(c, 66, 58, 12), WHITE, 0.7)
    save(c, "node")


if __name__ == "__main__":
    panel()
    pill_set()
    circle_set()
    for name, fn in ICONS.items():
        icon(name, fn)
    coin()
    hint_token()
    piece_icons()
    logo()
    flourish()
    symbols()
    node()
    with open(os.path.join(OUT, "slices.json"), "w") as f:
        json.dump(slices, f, indent=1)
    print("UI sprites written to", OUT)
