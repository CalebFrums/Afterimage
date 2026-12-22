"""Afterimage icon: a hooded figure with one line of light for eyes, and its red and teal echoes, in front of a broken red disc.
python tools/icon/make_icon.py  ->  images/icon.png (512x512). Needs Pillow and numpy."""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'images')
S = 2048                                    # drawn at 4x, scaled down for clean edges
RED, TEAL = (255, 18, 40), (0, 216, 240)


def curve(points, n=48):
    """a smooth closed line through the points (Catmull-Rom); a point given twice is a corner"""
    p = np.array(points, float)
    out = []
    for i in range(len(p)):
        a, b, c, d = p[i - 1], p[i], p[(i + 1) % len(p)], p[(i + 2) % len(p)]
        for t in np.linspace(0, 1, n, endpoint=False):
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return [(x * S, y * S) for x, y in out]


def both(right):
    """the right half, from the top down, and its mirror image"""
    left = [(1 - x, y) for x, y in reversed(right)]
    return right + (left[1:] if left[0] == right[-1] else left)


HOOD = curve(both([(0.500, 0.105), (0.500, 0.105), (0.590, 0.180), (0.672, 0.300), (0.708, 0.440), (0.704, 0.550), (0.690, 0.640), (0.620, 0.715), (0.500, 0.745)]))
FACE = curve(both([(0.500, 0.262), (0.500, 0.262), (0.570, 0.335), (0.610, 0.440), (0.600, 0.550), (0.545, 0.645), (0.500, 0.668)]))
COAT = curve(both([(0.500, 0.560), (0.640, 0.590), (0.735, 0.655), (0.870, 0.735), (0.955, 0.850), (0.985, 1.060), (0.985, 1.060)]))
COLLAR = [[(x * S, y * S) for x, y in q] for q in (
    [(0.640, 0.600), (0.768, 0.555), (0.735, 0.770), (0.585, 1.010), (0.553, 1.010), (0.612, 0.790)],
    [(0.360, 0.600), (0.232, 0.555), (0.265, 0.770), (0.415, 1.010), (0.447, 1.010), (0.388, 0.790)])]


def mask(*shapes):
    m = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(m)
    for s in shapes:
        d.polygon(s, fill=255)
    return m


def soft(m, r):
    return np.asarray(m.filter(ImageFilter.GaussianBlur(r * S)), float) / 255


def hard(m):
    return np.asarray(m, float) / 255


def rim(m, wide):
    """light along the inside of an edge"""
    return hard(m) * np.clip(1.9 * (1 - soft(m, wide)), 0, 1)


def moved(a, dx):
    n = int(dx * S)
    a = np.roll(a, n, axis=1)
    a[:, :n] = a[:, n:n + 1] if n > 0 else a[:, :n]
    if n < 0:
        a[:, n:] = a[:, n - 1:n]
    return a


def main():
    yy, xx = np.mgrid[0:S, 0:S] / S
    pic = np.zeros((S, S, 3))

    def add(a, colour, k=1.0):
        pic[:] += a[..., None] * np.array(colour) / 255 * k

    def under(a, k=1.0):
        pic[:] *= (1 - np.clip(a * k, 0, 1))[..., None]

    # the night, and the disc behind him with its scan lines and torn edge
    add(np.clip(1.15 - 1.3 * np.hypot(xx - 0.5, yy - 0.42), 0, 1), (16, 30, 40))
    line = np.floor(yy * 64)
    tear = np.where((line % 13 == 4) | (line % 17 == 9), 0.035 * np.sin(line * 2.3), 0)
    far = np.hypot(xx - 0.5 - tear, yy - 0.40)
    disc = np.clip((0.375 - far) / 0.004, 0, 1)
    add(disc * (0.36 + 0.50 * np.clip(1.1 - 2.0 * yy, 0, 1)) * (0.72 + 0.28 * (np.sin(yy * np.pi * 128) > -0.2)), (235, 6, 22))
    add(np.exp(-np.clip(far - 0.375, 0, 1) / 0.055) * (1 - disc), (150, 8, 24), 0.55)

    body, hood, face = mask(HOOD, COAT, *COLLAR), mask(HOOD), mask(FACE)

    # where he was a moment ago
    for k, (off, light) in enumerate(((0.125, 0.40), (0.065, 0.85))):
        for side, colour in ((-1, RED), (1, TEAL)):
            m = moved(hard(body), side * off)
            under(m, 0.62)
            add(moved(rim(body, 0.020), side * off), colour, light)
            add(m, colour, 0.10 + 0.08 * k)

    # himself: nearly black cloth with cold light on every edge
    under(hard(body))
    add(hard(body), (9, 13, 17))
    add(rim(mask(COAT), 0.016), (150, 180, 195), 0.62)
    for c in COLLAR:
        m = mask(c)
        under(hard(m), 0.9)
        add(hard(m), (12, 17, 22))
        add(rim(m, 0.011), (200, 225, 235), 0.95)
    under(hard(hood))
    add(hard(hood), (12, 17, 22))
    folds = 0.5 + 0.5 * np.sin(70 * np.abs(xx - 0.5) - 16 * yy)
    add(hard(hood) * folds * np.clip((0.75 - yy) * 1.6, 0, 1), (44, 58, 68), 0.55)
    add(rim(hood, 0.024), (205, 230, 240), 0.95)
    under(hard(face))
    add(hard(face), (3, 4, 6))
    edge = np.clip(soft(face, 0.006) * (1 - hard(face)) * 2.6, 0, 1)
    add(edge, (215, 238, 246), 0.95)

    # the visor
    m = Image.new('L', (S, S), 0)
    ImageDraw.Draw(m).polygon([(x * S, y * S) for x, y in ((0.394, 0.436), (0.500, 0.452), (0.606, 0.436), (0.598, 0.462), (0.500, 0.492), (0.402, 0.462))], fill=255)
    inside = np.maximum(hard(face), 0.35)
    for r, k in ((0.060, 1.5), (0.024, 1.3), (0.008, 0.9)):
        add(soft(m, r) * inside, (255, 16, 36), k)
    add(hard(m), (255, 120, 120), 0.95)
    add(soft(m, 0.004) ** 3, (255, 225, 220), 0.75)

    # the mark on his chest: an A without its bar, and its echo
    for k, light in enumerate((1.0, 0.45)):
        m = Image.new('L', (S, S), 0)
        y = 0.812 + 0.060 * k
        ImageDraw.Draw(m).polygon([(a * S, b * S) for a, b in ((0.500, y), (0.562, y + 0.092), (0.530, y + 0.092), (0.500, y + 0.045), (0.470, y + 0.092), (0.438, y + 0.092))], fill=255)
        add(soft(m, 0.016), (255, 16, 36), 0.7 * light)
        add(hard(m), (255, 34, 48), light)

    img = Image.fromarray((255 * np.clip(1 - np.exp(-1.55 * pic), 0, 1)).astype('uint8'))
    round_ = Image.new('L', (S, S), 0)
    ImageDraw.Draw(round_).rounded_rectangle([0, 0, S - 1, S - 1], radius=int(0.17 * S), fill=255)
    img.putalpha(round_)
    os.makedirs(OUT, exist_ok=True)
    img.resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, 'icon.png'), optimize=True)


main()
