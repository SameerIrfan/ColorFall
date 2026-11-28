"""Build Colorfall's launcher, store graphics and Unity illustration textures."""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from sdf import Canvas, arc, circle, hexrgb, polygon, rbox, ring, star_pts, union, vgrad

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
ILLUSTRATIONS = HERE / "Illustrations"
OUT = ROOT / "Assets/_Colorfall/Art/Icon"
UI = ROOT / "Assets/_Colorfall/Resources/UI"
STORE = ROOT / "Docs/store-listing"
PAPER = hexrgb("#FFFCF0")
DARK = "#07383D"
WORLDS = ("#113F41", "#3F2B23", "#32213F", "#183851")


def background(size):
    c = Canvas(size, size)
    c.over(vgrad(c, hexrgb("#10575A"), hexrgb("#08313D")), 1)
    radius = np.hypot(c.x - size * 0.49, c.y - size * 0.49) / size
    c.over(hexrgb("#42A69A"), np.clip(1 - radius / 0.69, 0, 1) ** 2 * 0.65)
    c.fill(ring(c, size * 0.5, size * 0.5, size * 0.385, size * 0.0019), PAPER, 0.13)
    return c


def pipe_emblem(c, scale):
    """Glass elbow and falling drop, with enough padding for adaptive masks."""
    k = c.w / 1024 * scale
    c.x = (c.x - c.w / 2) / k + 512
    c.y = (c.y - c.h / 2) / k + 512
    bend = arc(c, 532, 514, 177, 76, np.pi / 2, np.pi)
    tube = union(bend, rbox(c, 355, 458, 76, 79, 15), rbox(c, 596, 691, 90, 76, 16))
    c.fill(tube - 14, hexrgb("#07545D"), soft=2.6)
    c.fill(tube, vgrad(c, hexrgb("#D1FFF1"), hexrgb("#25A1AE"), 376, 780), soft=2.6)
    c.fill(tube + 16, vgrad(c, hexrgb("#61E8D8"), hexrgb("#087F97"), 406, 775), soft=2.4)
    c.fill(arc(c, 532, 514, 204, 9, np.radians(98), np.radians(172)), PAPER, 0.91, soft=2)
    c.fill(rbox(c, 320, 494, 9, 49, 9), PAPER, 0.82, soft=2)
    for x, y, w, h in ((355, 412, 99, 25), (664, 691, 29, 99)):
        cuff = rbox(c, x, y, w, h, 16)
        c.fill(cuff - 5, hexrgb("#8E4D33"), soft=2)
        c.fill(cuff, vgrad(c, hexrgb("#FFF1AB"), hexrgb("#D78B47"), y - h, y + h), soft=2)
        c.fill(rbox(c, x - w * 0.17, y - h * 0.5, w * 0.6, 3, 3), PAPER, 0.82, soft=2)

    drop = union(circle(c, 355, 309, 53), polygon(c, [(355, 209), (404, 289), (306, 289)]) - 8)
    c.fill(drop - 9, hexrgb("#993F48"), soft=2)
    c.fill(drop, vgrad(c, hexrgb("#FFD2A9"), hexrgb("#F37373"), 209, 362), soft=2)
    c.fill(arc(c, 355, 307, 33, 6, np.radians(143), np.radians(210)), PAPER, 0.92, soft=2)
    for x, y, r in ((574, 364, 49), (663, 461, 23), (262, 568, 20)):
        c.fill(polygon(c, star_pts(x, y, r, r * 0.3, 4)) - 2, hexrgb("#FFE3A0"), soft=2)


def launcher():
    size = 768
    full = background(size)
    pipe_emblem(full, 1)
    image = full.image()
    image.save(OUT / "icon_legacy.png", optimize=True)
    mask = Image.new("L", image.size)
    ImageDraw.Draw(mask).ellipse((0, 0, size - 1, size - 1), fill=255)
    image.copy().convert("RGB").resize((512, 512), Image.Resampling.LANCZOS).save(
        STORE / "play_icon_512.png", optimize=True
    )
    image.putalpha(mask)
    image.save(OUT / "icon_round.png", optimize=True)
    background(size).image().save(OUT / "icon_adaptive_bg.png", optimize=True)
    fg = Canvas(size, size)
    pipe_emblem(fg, 0.76)
    fg.image().save(OUT / "icon_adaptive_fg.png", optimize=True)


def feather(image, left, right, top, bottom):
    """Fade photo edges for clean compositing with the Unity canvas."""
    y, x = np.mgrid[:image.height, :image.width]
    a = np.clip(np.minimum.reduce([
        x / left, (image.width - 1 - x) / right,
        y / top, (image.height - 1 - y) / bottom,
    ]), 0, 1)
    result = image.convert("RGBA")
    result.putalpha(Image.fromarray((255 * a * a * (3 - 2 * a)).astype(np.uint8)))
    return result


def illustrations():
    garden = Image.open(ILLUSTRATIONS / "glass-garden.png").convert("RGB")
    hero = garden.crop((0, 248, 1024, 1236))
    feather(hero, 54, 54, 57, 82).save(UI / "illustration_home.png", optimize=True)
    atlas = Image.open(ILLUSTRATIONS / "worlds.png").convert("RGB")
    half = atlas.width // 2
    for i, fill in enumerate(WORLDS):
        x, y = i % 2 * half, i // 2 * half
        tile = atlas.crop((x + 2, y + 2, x + half - 2, y + half - 2))
        tile = tile.resize((300, 300), Image.Resampling.LANCZOS)
        badge = tile.convert("RGBA")
        disk = Image.new("L", badge.size)
        ImageDraw.Draw(disk).ellipse((4, 4, 295, 295), fill=255)
        badge.putalpha(disk)
        ImageDraw.Draw(badge).ellipse((8, 8, 291, 291), outline="#E6BF7F", width=3)
        badge.save(UI / f"world_badge_{i+1}.png", optimize=True)
        tile = feather(tile, 54, 40, 32, 40)
        panel = Image.new("RGBA", (1000, 344), fill)
        panel.alpha_composite(tile, (581, 18))
        mask = Image.new("L", panel.size)
        brush = ImageDraw.Draw(mask)
        brush.rounded_rectangle((1, 1, 998, 342), radius=45, fill=255)
        panel.putalpha(mask)
        ImageDraw.Draw(panel).rounded_rectangle(
            (4, 4, 995, 339), radius=42, outline="#D8AA6E", width=2,
        )
        panel.save(UI / f"illustration_world_{i+1}.png", optimize=True)

    c = Canvas(512, 912)
    c.over(vgrad(c, hexrgb("#175A59"), hexrgb(DARK)), 1)
    for x, y, r in ((53, 347, 19), (457, 477, 21), (63, 764, 28), (447, 824, 19)):
        c.fill(polygon(c, star_pts(x, y, r, r * 0.32, 4)), PAPER, 0.12)
        c.fill(circle(c, x + 21, y - 26, 3), PAPER, 0.14)
    c.image().convert("RGB").save(UI / "map_backdrop.png", optimize=True)
    return garden


def store_graphic(garden, font_path):
    image = Image.new("RGBA", (1024, 500), DARK)
    art = garden.crop((0, 262, 1024, 1190)).resize((543, 493), Image.Resampling.LANCZOS)
    image.alpha_composite(feather(art, 94, 28, 33, 37), (481, 4))
    logo = Image.open(UI / "logo.png")
    logo.thumbnail((466, 162), Image.Resampling.LANCZOS)
    image.alpha_composite(logo, (48, 147))
    font = ImageFont.truetype(font_path, 31)
    if "Variable" in str(font_path) or "[" in str(font_path):
        font.set_variation_by_axes([40, 590, 50, 1])
    draw = ImageDraw.Draw(image)
    draw.text((69, 306), "The Art of Flow", font=font, fill="#C7E9D5")
    draw.rounded_rectangle((69, 370, 157, 375), radius=2, fill="#82E3C8")
    draw.rounded_rectangle((169, 370, 196, 375), radius=2, fill="#F8D282")
    draw.rounded_rectangle((208, 370, 223, 375), radius=2, fill="#F59A8B")
    image.convert("RGB").save(STORE / "feature_graphic_1024x500.png", optimize=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--display-font", default=HERE / "Fonts/Fraunces-Variable.ttf")
    args = parser.parse_args()
    for directory in (OUT, UI, STORE):
        directory.mkdir(parents=True, exist_ok=True)
    launcher()
    store_graphic(illustrations(), args.display_font)
