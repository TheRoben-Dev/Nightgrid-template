#!/usr/bin/env python3
"""Draws the app's placeholder art: Steam library images (capsule, wide, hero, logo, icon) into
data/steam-art/, and the app icon (src/<App>.App/icon.ico from the same drawing as icon.svg).

The look is deliberately neutral: the Nightgrid theme's void black, a dot grid, one magenta cell and
the wordmark from AppInfo.cs. Replace this with your app's own art when it has some.
Needs Pillow:  python3 -m pip install pillow
Run:           python3 tools/art/make_steam_art.py
"""
import glob
import os
import re

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "data", "steam-art")
APP_DIR = glob.glob(os.path.join(ROOT, "src", "*.App"))[0]
FONT = os.path.join(APP_DIR, "Assets", "Fonts", "ChakraPetch-SemiBold.ttf")
BG_TOP, BG_BOTTOM = (16, 18, 26), (7, 8, 11)
ACCENT = (255, 42, 109)
DOT = (31, 38, 51)
TEXT = (230, 237, 243)


def app_info():
    src = open(glob.glob(os.path.join(ROOT, "src", "*.Core", "AppInfo.cs"))[0], encoding="utf-8").read()
    get = lambda key: re.search(rf'const string {key} = "([^"]*)"', src).group(1)
    return get("Wordmark"), get("Name")


WORDMARK, NAME = app_info()


def gradient(w, h):
    img = Image.new("RGB", (w, h))
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / max(1, h - 1)
        d.line([(0, y), (w, y)], fill=tuple(int(BG_TOP[i] * (1 - t) + BG_BOTTOM[i] * t) for i in range(3)))
    return img


def dots(img, step, r):
    d = ImageDraw.Draw(img)
    w, h = img.size
    for y in range(step // 2, h, step):
        for x in range(step // 2, w, step):
            d.ellipse((x - r, y - r, x + r, y + r), fill=DOT)


def mark(img, cx, cy, cell):
    """The placeholder logo: a 3x3 grid of chamfered cells, the centre one lit."""
    d = ImageDraw.Draw(img)
    glow = Image.new("RGBA", img.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse((cx - cell * 1.6, cy - cell * 1.6, cx + cell * 1.6, cy + cell * 1.6), fill=ACCENT + (90,))
    glow = glow.filter(ImageFilter.GaussianBlur(cell * 0.9))
    img.alpha_composite(glow) if img.mode == "RGBA" else img.paste(glow, (0, 0), glow)
    gap = cell * 0.22
    cut = cell * 0.22
    for row in range(3):
        for col in range(3):
            x0 = cx + (col - 1.5) * cell + (col - 1) * gap + gap / 2
            y0 = cy + (row - 1.5) * cell + (row - 1) * gap + gap / 2
            x1, y1 = x0 + cell, y0 + cell
            poly = [(x0 + cut, y0), (x1, y0), (x1, y1 - cut), (x1 - cut, y1), (x0, y1), (x0, y0 + cut)]
            lit = row == 1 and col == 1
            d.polygon(poly, fill=ACCENT if lit else (21, 26, 34), outline=None if lit else (44, 52, 68))


def wordmark(d, cx, cy, size):
    f = ImageFont.truetype(FONT, int(size))
    spacing = size * 0.16
    widths = [d.textlength(ch, font=f) for ch in WORDMARK]
    x = cx - (sum(widths) + spacing * (len(WORDMARK) - 1)) / 2
    for ch, w in zip(WORDMARK, widths):
        d.text((x, cy), ch, font=f, fill=TEXT, anchor="lm")
        x += w + spacing


def fit(size, width):
    """Largest font size (<= size) whose wordmark fits in width."""
    f = ImageFont.truetype(FONT, int(size))
    probe = ImageDraw.Draw(Image.new("L", (1, 1)))
    total = sum(probe.textlength(ch, font=f) for ch in WORDMARK) + size * 0.16 * (len(WORDMARK) - 1)
    return size if total <= width else size * width / total


def canvas(w, h, ss=2):
    img = gradient(w * ss, h * ss).convert("RGBA")
    dots(img, 24 * ss, 1.6 * ss)
    return img


def finish(img, w, h):
    return img.resize((w, h), Image.LANCZOS)


def capsule():
    ss = 2
    img = canvas(600, 900, ss)
    mark(img, 300 * ss, 360 * ss, 70 * ss)
    wordmark(ImageDraw.Draw(img), 300 * ss, 640 * ss, fit(64, 520) * ss)
    return finish(img, 600, 900)


def wide():
    ss = 2
    img = canvas(920, 430, ss)
    mark(img, 230 * ss, 215 * ss, 52 * ss)
    wordmark(ImageDraw.Draw(img), 600 * ss, 215 * ss, fit(60, 520) * ss)
    return finish(img, 920, 430)


def hero():
    ss = 1
    img = canvas(1920, 620, ss)
    mark(img, 1480, 310, 80)
    return img


def logo():
    ss = 2
    img = Image.new("RGBA", (1280 * ss, 720 * ss), (0, 0, 0, 0))
    wordmark(ImageDraw.Draw(img), 640 * ss, 360 * ss, fit(150, 1180) * ss)
    return finish(img, 1280, 720)


def icon():
    ss = 4
    s = 512
    img = Image.new("RGBA", (s * ss, s * ss), (0, 0, 0, 0))
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, s * ss - 1, s * ss - 1), radius=112 * ss, fill=255)
    bg = gradient(s * ss, s * ss).convert("RGBA")
    mark(bg, s * ss / 2, s * ss / 2, 112 * ss)
    img.paste(bg, (0, 0), mask)
    return img.resize((s, s), Image.LANCZOS)


def main():
    os.makedirs(OUT, exist_ok=True)
    capsule().convert("RGB").save(os.path.join(OUT, "capsule.png"), optimize=True)
    wide().convert("RGB").save(os.path.join(OUT, "wide.png"), optimize=True)
    hero().convert("RGB").save(os.path.join(OUT, "hero.png"), optimize=True)
    logo().save(os.path.join(OUT, "logo.png"), optimize=True)
    ic = icon()
    ic.save(os.path.join(OUT, "icon.png"), optimize=True)
    ic.save(os.path.join(APP_DIR, "icon.ico"), sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
    print(f"{NAME}: wrote {OUT} and {os.path.join(APP_DIR, 'icon.ico')}")


if __name__ == "__main__":
    main()
