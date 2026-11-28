"""Generates every Colorfall UI sprite into Assets/_Colorfall/Resources/UI.

Design language ("Luminous Ceramic UI"):
  * porcelain cards with a hairline brass inlay and soft shadows
  * buttons = brass rim + tinted glossy body + white gloss overlay (three stacked sprites)
  * icons are single-colour glyphs with rounded strokes (tinted in Unity)
Run:  python Tools/art/make_ui.py
"""
import argparse
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

sys.path.insert(0, os.path.dirname(__file__))
from sdf import *  # noqa

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Colorfall", "Resources", "UI")
os.makedirs(OUT, exist_ok=True)

INK = hexrgb("#123E40")
PAPER = hexrgb("#FFFCF0")
PORCELAIN = hexrgb("#E6F0E5")
CREAM = hexrgb("#D2E1D3")
BRASS = hexrgb("#AF7040")
BRASS_L = hexrgb("#FFD68B")
BRASS_D = hexrgb("#794834")
GLASS = hexrgb("#C4F5ED")
GLASS_EDGE = hexrgb("#397D81")
WHITE = (1.0, 1.0, 1.0)

slices = {}


def save(c, name, border=None):
    c.save(os.path.join(OUT, name + ".png"))
    if border is not None:
        slices[name] = border


# ---------------------------------------------------------------- panels

def panel():
    for name, inlay in (("panel", True), ("card", False)):
        c = Canvas(192, 192)
        body = rbox(c, 96, 95, 93, 91, 52)
        c.fill(rbox(c, 96, 99, 93, 90, 52), hexrgb("#A3C5B5"))
        c.fill(body, vgrad(c, WHITE, CREAM))
        c.fill(body + 4, vgrad(c, PAPER, PORCELAIN))
        if inlay:
            inlay_line = rbox(c, 96, 95, 82, 80, 43)
            c.fill(np.abs(inlay_line) - 1.4, BRASS, 0.54)
        save(c, name, 70)

    for name, size, radius, border in (("rounded", 192, 52, 70), ("rounded_small", 96, 22, 32)):
        c = Canvas(size, size)
        mid = size / 2
        c.fill(rbox(c, mid, mid, mid - 2, mid - 2, radius), WHITE)
        save(c, name, border)

    c = Canvas(256, 256)
    c.fill(rbox(c, 128, 128, 81, 81, 49), (0, 0, 0))
    c.rgba = blur_alpha(c.rgba, 17).copy()
    c.rgba[..., :3] = 0
    save(c, "shadow", 110)

# ---------------------------------------------------------------- buttons

def pill_set():
    w, h = 256, 144
    c = Canvas(w, h)
    c.fill(rbox(c, 128, 74, 126, 68, 54), WHITE)
    save(c, "pill_rim", 68)

    c = Canvas(w, h)
    edge = rbox(c, 128, 69, 120, 62, 50)
    c.fill(edge, vgrad(c, WHITE, (0.63, 0.76, 0.74), 6, 135))
    c.fill(edge + 3.2, vgrad(c, WHITE, (0.84, 0.92, 0.87), 24, 132))
    save(c, "pill_body", 68)

    c = Canvas(w, h)
    c.fill(rbox(c, 128, 23, 96, 5, 5), WHITE, 0.40, soft=2)
    save(c, "pill_gloss", 68)

def circle_set():
    S = 192
    c = Canvas(S, S)
    c.fill(circle(c, S / 2, S / 2, S / 2 - 3), WHITE)
    save(c, "circle_rim")

    c = Canvas(S, S)
    g = vgrad(c, (1, 1, 1), (0.79, 0.89, 0.86), 12, S - 12)
    c.fill(circle(c, S / 2, S / 2 - 5, S / 2 - 11), g)
    c.fill(circle(c, S / 2, S / 2 + 26, S / 2 - 40), (0.7, 0.7, 0.72), 0.3, soft=14)
    save(c, "circle_body")

    c = Canvas(S, S)
    hl = inter(circle(c, S / 2, S / 2, S / 2 - 22), circle(c, S / 2, S / 2 + 46, S / 2 - 6) * -1)
    c.fill(hl, WHITE, 0.24, soft=3)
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
    # Preserve tintable artwork and open up each glyph at phone sizes.
    scale = size / 128.0
    d = draw(c, scale)
    c.fill(d - (0.65 * scale if name.endswith("outline") else 1.55 * scale), WHITE)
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
    bag = polygon(c, [(35*k, 44*k), (93*k, 44*k), (101*k, 100*k), (27*k, 100*k)]) - 7*k
    handle = arc(c, 64*k, 45*k, 17*k, 5*k, np.pi, 2*np.pi)
    glint = polygon(c, star_pts(64*k, 73*k, 17*k, 6*k, 4)) - 1*k
    return sub(union(bag, handle), glint)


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
    tip = polygon(c, [(22 * k, 44 * k), (44 * k, 30 * k), (46 * k, 60 * k)]) - 2 * k
    return union(arc(c, 64 * k, 64 * k, 34 * k, 7 * k, np.radians(210), np.radians(150)), tip)


def ic_info(c, k):
    return union(circle(c, 64 * k, 34 * k, 10 * k), rbox(c, 64 * k, 78 * k, 9 * k, 28 * k, 5 * k))


def ic_levels(c, k):
    route = polyline(c, [(34*k, 89*k), (34*k, 42*k), (90*k, 42*k), (90*k, 89*k)], 5*k)
    stops = union(*[circle(c, x*k, y*k, 13*k) for x, y in [(34, 89), (34, 42), (90, 42), (90, 89)]])
    return union(route, stops)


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
    c.fill(d_core - 1.5*k, GLASS_EDGE)
    c.fill(d_core + 2.5*k, vgrad(c, hexrgb("#EEFFFA"), hexrgb("#64B9BF")))
    c.fill(d_core + 10*k, vgrad(c, hexrgb("#AECFFF"), hexrgb("#84E7D4")), 0.85)


def piece_icons():
    S = 192
    M = S / 2
    r = 21
    E = 76  # arm end distance from centre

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
            c.fill(rbox(c, cx, cy, hw + 2, hh + 2, 4), BRASS_D)
            c.fill(rbox(c, cx, cy - 1, hw, hh, 3), vgrad(c, BRASS_L, BRASS))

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
    c.fill(np.abs(rbox(c, M, M, 54, 54, 22)) - 3, BRASS)
    for dx, dy in [N, Ee, Ss, W]:
        cx, cy = M + dx * (E - 10), M + dy * (E - 10)
        hw, hh = (7, r + 6) if dx != 0 else (r + 6, 7)
        c.fill(rbox(c, cx, cy, hw, hh, 3), vgrad(c, BRASS_L, BRASS))
    save(c, "piece_reservoir")


def logo(font_path):
    """Ivory glaze, deep teal edge and a three-colour glass inlay."""
    font = ImageFont.truetype(font_path, 205)
    if "Variable" in str(font_path) or "[" in str(font_path):
        font.set_variation_by_axes([66, 780, 55, 1])
    word = "Colorfall"
    x0, y0, x1, y1 = font.getbbox(word)
    pad = 31
    w, h = x1 - x0 + pad * 2, y1 - y0 + pad * 2 + 12
    mask = Image.new("L", (w, h))
    ImageDraw.Draw(mask).text((pad - x0, pad - y0), word, font=font, fill=255)
    c = Canvas(w, h)

    def alpha(mask):
        return np.asarray(mask, dtype=np.float32) / 255

    shadow = Image.new("L", mask.size)
    shadow.paste(mask.filter(ImageFilter.MaxFilter(23)), (0, 12))
    c.over(hexrgb("#06292E"), alpha(shadow.filter(ImageFilter.GaussianBlur(7))) * 0.78)
    c.over(hexrgb("#10666B"), alpha(mask.filter(ImageFilter.MaxFilter(23))))
    c.over(hexrgb("#FFF5D7"), alpha(mask.filter(ImageFilter.MaxFilter(9))))
    stops = np.array([hexrgb(tint) for tint in ("#9BE8D6", "#C7EEDD", "#F9BB9D", "#FFE5A0", "#9BE8D6")])
    x = np.linspace(0, 1, w)
    tones = np.stack([np.interp(x, np.linspace(0, 1, len(stops)), stops[:, i]) for i in range(3)], axis=-1)
    t = np.clip((c.y - h * 0.24) / (h * 0.58), 0, 1)[..., None]
    col = np.array(hexrgb("#FFF7E0")) * (1 - t) + tones * t
    c.over(col, alpha(mask))
    save(c, "logo")


def reward_art():
    for name, top, bottom, rim in (
        ("reward_star", "#FFF4A1", "#F5AD47", "#AD6637"),
        ("reward_empty", "#EEF2E8", "#C6D6CD", "#A2B6AA"),
    ):
        c = Canvas(160, 160)
        star = polygon(c, star_pts(80, 80, 61, 32)) - 5
        c.fill(star - 4, hexrgb(rim))
        c.fill(star + 2.5, vgrad(c, hexrgb(top), hexrgb(bottom), 18, 135))
        c.fill(np.abs(star + 7) - 0.8, WHITE, 0.52)
        c.fill(circle(c, 66, 52, 4), WHITE, 0.8)
        save(c, name)

    c = Canvas(192, 192)
    droplet = union(circle(c, 92, 108, 43), polygon(c, [(92, 36), (133, 94), (51, 94)]) - 5)
    c.fill(droplet - 4, hexrgb("#28767A"))
    c.fill(droplet, vgrad(c, hexrgb("#C8FFF0"), hexrgb("#4AC8C1"), 42, 155))
    c.fill(arc(c, 91, 108, 32, 4, np.radians(125), np.radians(209)), WHITE, 0.85)
    c.fill(polygon(c, star_pts(144, 47, 24, 8, 4)), hexrgb("#FFCA69"))
    c.fill(circle(c, 51, 47, 5), hexrgb("#F9AB94"))
    save(c, "retry_drop")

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
    for name, top, bottom, rim in (
        ("node", "#FDFBF0", "#D7E5DB", "#BFA16A"),
        ("node_current", "#8AF4D8", "#36AE9E", "#B2F7DE"),
        ("node_done", "#FFF7DB", "#F4D497", "#DB9950"),
        ("node_locked", "#DDE8E1", "#AABFBA", "#738D86"),
    ):
        c = Canvas(192, 192)
        c.fill(circle(c, 96, 104, 85), hexrgb("#103F41"), 0.50, soft=6)
        c.fill(circle(c, 96, 93, 86), hexrgb(rim))
        c.fill(circle(c, 96, 89, 78), vgrad(c, hexrgb(top), hexrgb(bottom), 13, 171))
        c.fill(ring(c, 96, 89, 72, 1.2), WHITE, 0.64)
        save(c, name)

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--display-font", default=os.path.join(os.path.dirname(__file__), "Fonts", "Fraunces-Variable.ttf"))
    args = parser.parse_args()
    panel()
    pill_set()
    circle_set()
    for name, fn in ICONS.items():
        icon(name, fn)
    coin()
    hint_token()
    piece_icons()
    logo(args.display_font)
    reward_art()
    flourish()
    symbols()
    node()
    with open(os.path.join(OUT, "slices.json"), "w") as f:
        json.dump(slices, f, indent=1)
    print("UI sprites written to", OUT)
