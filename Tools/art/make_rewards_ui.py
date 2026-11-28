"""Reward-screen sprites (daily bonus, lucky spin, Flow Pass) in the art pack's style.

Uses the same SDF helpers, palette and icon rules as make_ui.py and writes into Assets/_Colorfall/Resources/UI.
Run:  python Tools/art/make_rewards_ui.py      (make_ui.py does not overwrite these files)
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(__file__))
from sdf import *  # noqa
import make_ui as M  # palette, save(), icon()

MINT = hexrgb("#92E9CC")
PEACH = hexrgb("#F6A48F")
BLUE = hexrgb("#AFD3FA")
LIME = hexrgb("#C4E6A0")
TEAL = hexrgb("#07383D")
TEAL_RIM = hexrgb("#428A80")

# Segment order clockwise from the top; the game places prize icons at the same angles (WheelSegments in code).
WHEEL_COLOURS = [MINT, PEACH, BLUE, LIME, MINT, PEACH, BLUE, hexrgb("#FFD68B")]


def angle_field(c, cx, cy):
    """Clockwise angle from 12 o'clock, 0..2pi, for every pixel."""
    y, x = np.mgrid[0:c.h, 0:c.w].astype(np.float32)
    a = np.arctan2(x + 0.5 - cx, -(y + 0.5 - cy))
    return np.mod(a, 2 * np.pi)


def wheel():
    S = 640
    c = Canvas(S, S)
    cx = cy = S / 2
    R = 300
    a = angle_field(c, cx, cy)
    seg = 2 * np.pi / 8
    # drop shadow, deep teal rim
    c.fill(circle(c, cx, cy + 10, R + 14), TEAL, 0.35, soft=10)
    c.fill(circle(c, cx, cy, R + 14), TEAL)
    c.fill(ring(c, cx, cy, R + 7, 3), TEAL_RIM)
    disc = circle(c, cx, cy, R)
    for i, col in enumerate(WHEEL_COLOURS):
        lo = (i - 0.5) * seg
        # angular distance to the wedge (in pixels at this radius) -> SDF-ish mask
        d_ang = np.abs(np.mod(a - lo, 2 * np.pi) - seg / 2) - seg / 2
        y, x = np.mgrid[0:c.h, 0:c.w].astype(np.float32)
        r = np.sqrt((x + 0.5 - cx) ** 2 + (y + 0.5 - cy) ** 2)
        wedge = np.maximum(disc, d_ang * np.maximum(r, 1))
        light = tuple(min(1.0, v * 1.08 + 0.05) for v in col)
        c.fill(wedge, vgrad(c, light, col, cy - R, cy + R))
    # paper separators between segments
    for i in range(8):
        ang = (i + 0.5) * seg
        ex, ey = cx + np.sin(ang) * R, cy - np.cos(ang) * R
        c.fill(segment(c, cx, cy, ex, ey, 3.2), M.PAPER, 0.95)
    # inner glaze ring and brass studs on the rim
    c.fill(ring(c, cx, cy, R - 6, 2), M.WHITE, 0.55)
    for i in range(16):
        ang = i * seg / 2
        sx, sy = cx + np.sin(ang) * (R + 7), cy - np.cos(ang) * (R + 7)
        c.fill(circle(c, sx, sy, 7.5), M.BRASS_D)
        c.fill(circle(c, sx, sy - 1, 6), vgrad(c, M.BRASS_L, M.BRASS, sy - 7, sy + 6))
    # soft highlight on the upper left
    c.fill(arc(c, cx, cy, R - 40, 10, np.radians(-150), np.radians(-100)), M.WHITE, 0.35)
    M.save(c, "wheel")


def wheel_hub():
    S = 160
    c = Canvas(S, S)
    c.fill(circle(c, 80, 84, 62), M.BRASS_D)
    c.fill(circle(c, 80, 80, 62), vgrad(c, M.BRASS_L, M.BRASS, 18, 142))
    c.fill(ring(c, 80, 80, 48, 3), M.BRASS_D, 0.5)
    c.fill(circle(c, 80, 80, 34), vgrad(c, hexrgb("#C8FFF0"), hexrgb("#4AC8C1"), 46, 114))
    c.fill(circle(c, 66, 64, 9), M.WHITE, 0.7)
    M.save(c, "wheel_hub")


def wheel_pointer():
    W, H = 128, 168
    c = Canvas(W, H)
    pts = [(64, 160), (24, 70), (104, 70)]
    body = union(circle(c, 64, 58, 44), polygon(c, pts) - 4)
    c.fill(body - 4, TEAL)
    c.fill(body + 2, vgrad(c, M.BRASS_L, M.BRASS, 14, 150))
    c.fill(circle(c, 64, 58, 18), TEAL)
    c.fill(circle(c, 64, 58, 12), vgrad(c, hexrgb("#C8FFF0"), hexrgb("#4AC8C1"), 46, 70))
    c.fill(circle(c, 50, 36, 6), M.WHITE, 0.6)
    M.save(c, "wheel_pointer")


def pass_ticket():
    W, H = 320, 220
    c = Canvas(W, H)
    shape = rbox(c, 160, 110, 140, 90, 26)
    notch = union(circle(c, 20, 110, 24), circle(c, 300, 110, 24))
    t = sub(shape, notch)
    c.fill(t - 6, M.BRASS_D)
    c.fill(t, vgrad(c, hexrgb("#FFF4A1"), hexrgb("#F5AD47"), 24, 200))
    c.fill(np.abs(sub(rbox(c, 160, 110, 118, 70, 16), notch + 10)) - 1.6, M.BRASS_D, 0.45)
    star = polygon(c, star_pts(160, 112, 46, 22)) - 3
    c.fill(star - 3, M.BRASS_D, 0.8)
    c.fill(star + 1.5, vgrad(c, hexrgb("#C8FFF0"), hexrgb("#4AC8C1"), 66, 160))
    c.fill(circle(c, 76, 56, 8), M.WHITE, 0.6)
    M.save(c, "pass_ticket")


def gift_box():
    S = 192
    c = Canvas(S, S)
    box = rbox(c, 96, 124, 66, 52, 12)
    lid = rbox(c, 96, 76, 76, 18, 10)
    c.fill(union(box, lid) - 5, TEAL)
    c.fill(box, vgrad(c, hexrgb("#F9C2B2"), PEACH, 72, 176))
    c.fill(lid, vgrad(c, hexrgb("#FFD8CB"), PEACH, 58, 94))
    ribbon = union(rbox(c, 96, 118, 13, 58, 3), rbox(c, 96, 76, 76, 7, 3))
    c.fill(ribbon, vgrad(c, M.BRASS_L, M.BRASS, 60, 176))
    # two ribbon loops leaning outwards + a knot
    loops = union(polygon(c, [(96, 62), (58, 34), (52, 52), (66, 64)]) - 7, polygon(c, [(96, 62), (134, 34), (140, 52), (126, 64)]) - 7)
    c.fill(loops - 2, M.BRASS_D)
    c.fill(loops, vgrad(c, M.BRASS_L, M.BRASS, 28, 70))
    c.fill(circle(c, 96, 60, 11) - 1, M.BRASS_D)
    c.fill(circle(c, 96, 59, 9), vgrad(c, M.BRASS_L, M.BRASS, 50, 68))
    c.fill(circle(c, 60, 104, 7), M.WHITE, 0.55)
    M.save(c, "gift_box")


# ----- tintable icons (white glyphs, tinted in Unity like the rest of the set)

def ic_calendar(c, k):
    body = rbox(c, 64 * k, 70 * k, 42 * k, 38 * k, 10 * k)
    top = rbox(c, 64 * k, 44 * k, 42 * k, 12 * k, 8 * k)
    rings = union(rbox(c, 44 * k, 30 * k, 5 * k, 11 * k, 4 * k), rbox(c, 84 * k, 30 * k, 5 * k, 11 * k, 4 * k))
    cells = union(*[rbox(c, (42 + 22 * (i % 3)) * k, (74 + 18 * (i // 3)) * k, 6 * k, 5 * k, 2 * k) for i in range(6)])
    return union(sub(union(body, top), cells), rings)


def ic_wheel(c, k):
    rim = ring(c, 64 * k, 64 * k, 40 * k, 8 * k)
    spokes = union(*[segment(c, 64 * k, 64 * k, (64 + np.sin(i * np.pi / 4) * 38) * k, (64 - np.cos(i * np.pi / 4) * 38) * k, 4 * k) for i in range(8)])
    hub = circle(c, 64 * k, 64 * k, 11 * k)
    pointer = polygon(c, [(64 * k, 36 * k), (52 * k, 12 * k), (76 * k, 12 * k)]) - 3 * k
    return union(rim, spokes, hub, pointer)


def ic_pass(c, k):
    t = sub(rbox(c, 64 * k, 64 * k, 48 * k, 32 * k, 9 * k), union(circle(c, 16 * k, 64 * k, 11 * k), circle(c, 112 * k, 64 * k, 11 * k)))
    star = polygon(c, star_pts(64 * k, 66 * k, 18 * k, 8 * k)) - 1 * k
    return sub(t, star)


if __name__ == "__main__":
    wheel()
    wheel_hub()
    wheel_pointer()
    pass_ticket()
    gift_box()
    for name, fn in (("calendar", ic_calendar), ("wheel", ic_wheel), ("pass", ic_pass)):
        M.icon(name, fn)
    print("reward sprites written to", M.OUT)
