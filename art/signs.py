"""Draws the Ontario road signs as PNG. Run: python3 art/signs.py"""
from PIL import Image, ImageDraw, ImageFont
import math, os
R = os.path.join(os.path.dirname(__file__), "..", "Assets", "G2", "Resources")
F = lambda s: ImageFont.truetype(os.path.join(R, "Fonts", "Atkinson-Bold.ttf"), s)
WHITE, BLACK, RED, LIME, BLUE = (245, 245, 245), (20, 20, 20), (190, 24, 32), (200, 225, 30), (20, 60, 140)
def img(w, h): i = Image.new("RGBA", (w, h), (0, 0, 0, 0)); return i, ImageDraw.Draw(i)
def poly(c, r, n, rot): return [(c + r * math.cos(rot + 2 * math.pi * k / n), c + r * math.sin(rot + 2 * math.pi * k / n)) for k in range(n)]
def text(d, x, y, s, size, fill): d.text((x, y), s, font=F(size), fill=fill, anchor="mm")
def save(i, n): i.save(os.path.join(R, "Signs", n + ".png"))

i, d = img(512, 512); a = math.pi / 8
d.polygon(poly(256, 270, 8, a), fill=WHITE); d.polygon(poly(256, 254, 8, a), fill=RED); text(d, 256, 252, "STOP", 170, WHITE); save(i, "stop")
for v in (30, 40, 50):
    i, d = img(384, 512); d.rounded_rectangle((2, 2, 381, 509), 28, fill=WHITE); d.rounded_rectangle((14, 14, 369, 497), 20, outline=BLACK, width=8)
    text(d, 192, 84, "MAXIMUM", 64, BLACK); text(d, 192, 262, str(v), 250, BLACK); text(d, 192, 438, "km/h", 72, BLACK); save(i, f"max{v}")
i, d = img(512, 512); d.polygon([(256, 4), (508, 220), (508, 508), (4, 508), (4, 220)], fill=BLACK); d.polygon([(256, 20), (494, 226), (494, 494), (18, 494), (18, 226)], fill=LIME)
for x, k in ((185, 1.0), (325, .82)):
    y = 455; h = 260 * k
    d.ellipse((x - 27 * k, y - h, x + 27 * k, y - h + 54 * k), fill=BLACK); d.polygon([(x - 34 * k, y - h + 62 * k), (x + 34 * k, y - h + 62 * k), (x + 44 * k, y - 90 * k), (x - 44 * k, y - 90 * k)], fill=BLACK)
    for s in (-1, 1): d.line([(x + s * 14 * k, y - 95 * k), (x + s * 26 * k, y)], fill=BLACK, width=int(20 * k)); d.line([(x + s * 30 * k, y - h + 75 * k), (x + s * 62 * k, y - 130 * k)], fill=BLACK, width=int(16 * k))
save(i, "school")
for n, t in (("maple", "Maple Cres"), ("orchard", "Orchard Ave")):
    i, d = img(768, 160); d.rounded_rectangle((0, 0, 767, 159), 18, fill=WHITE); d.rounded_rectangle((8, 8, 759, 151), 14, fill=BLUE); text(d, 384, 78, t, 104, WHITE); save(i, n)
