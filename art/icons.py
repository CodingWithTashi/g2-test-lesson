"""Draws the control icons as white shapes, four times too large and then scaled down. Run: python3 art/icons.py"""
from PIL import Image, ImageDraw
import math, os
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "G2", "Resources", "Icons"); N = 1024
def new(): im = Image.new("L", (N, N), 0); return im, ImageDraw.Draw(im)
def save(name, im): im = im.resize((256, 256), Image.LANCZOS); o = Image.new("RGBA", im.size, (255, 255, 255, 0)); o.putalpha(im); o.save(f"{OUT}/{name}.png")
def line(d, pts, w, fill=255):
    d.line(pts, fill=fill, width=w, joint="curve")
    for x, y in pts: d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=fill)
def arc_arrow(d, c, r, a0, a1, w, head):
    pts = [(c[0] + r * math.cos(math.radians(a)), c[1] + r * math.sin(math.radians(a))) for a in [a0 + (a1 - a0) * i / 40 for i in range(41)]]; line(d, pts[:-3], w); a = math.radians(a1); s = 1 if a1 > a0 else -1; t = (-math.sin(a) * s, math.cos(a) * s); n = (math.cos(a), math.sin(a)); e = pts[-1]
    d.polygon([(e[0] + t[0] * head * .7, e[1] + t[1] * head * .7), (e[0] + n[0] * head * .75 - t[0] * head * .5, e[1] + n[1] * head * .75 - t[1] * head * .5), (e[0] - n[0] * head * .75 - t[0] * head * .5, e[1] - n[1] * head * .75 - t[1] * head * .5)], fill=255)

im, d = new()                                           # left door mirror: housing, glass and arm
d.rounded_rectangle((110, 240, 800, 740), 170, fill=255); d.rounded_rectangle((180, 310, 730, 670), 110, fill=0); line(d, [(300, 590), (450, 410)], 44); line(d, [(440, 600), (560, 460)], 44); d.polygon([(780, 560), (930, 600), (930, 800), (700, 720)], fill=255); save("mirror", im)
im, d = new()                                           # centre mirror on its stem
line(d, [(512, 200), (512, 380)], 70); d.rounded_rectangle((400, 150, 624, 220), 30, fill=255); d.rounded_rectangle((60, 350, 964, 760), 180, fill=255); d.rounded_rectangle((128, 418, 896, 692), 120, fill=0); line(d, [(300, 630), (430, 480)], 44); line(d, [(440, 630), (560, 490)], 44); save("centre", im)
def head(name, a1):                                     # the driver from above, with the way the head turns
    im, d = new(); d.rounded_rectangle((170, 600, 854, 900), 150, fill=255); d.ellipse((330, 390, 694, 790), fill=0); d.ellipse((362, 420, 662, 760), fill=255); d.polygon([(470, 440), (512, 365), (554, 440)], fill=255); arc_arrow(d, (512, 590), 400, -90, a1, 62, 150); save(name, im)
head("shoulder", -208); head("side", -165)
im, d = new()                                           # steering wheel
d.ellipse((40, 40, 984, 984), fill=255); d.ellipse((136, 136, 888, 888), fill=0); d.rounded_rectangle((90, 440, 934, 570), 50, fill=255); d.polygon([(440, 560), (584, 560), (560, 940), (464, 940)], fill=255); d.rounded_rectangle((350, 390, 674, 650), 100, fill=255); d.rounded_rectangle((376, 416, 648, 624), 80, fill=150); save("wheel", im)
def pedal(name, box, ribs, r):
    im, d = new(); d.rounded_rectangle(box, r, fill=255); x0, y0, x1, y1 = box
    for k in range(ribs): y = y0 + (y1 - y0) * (k + 1) / (ribs + 1); d.rounded_rectangle((x0 + 70, y - 20, x1 - 70, y + 20), 20, fill=0)
    save(name, im)
pedal("brake", (110, 270, 914, 754), 3, 120); pedal("gas", (330, 90, 694, 934), 6, 110)
im, d = new(); [d.rounded_rectangle((x, 220, x + 150, 804), 50, fill=255) for x in (290, 584)]; save("pause", im)
im, d = new()                                           # change lane: an arrow that steps across the dashed line
[d.rounded_rectangle((482, y, 542, y + 170), 24, fill=255) for y in (70, 790)]
line(d, [(720, 930), (720, 700), (300, 430), (300, 260)], 84); d.polygon([(300, 70), (150, 290), (450, 290)], fill=255); save("lane", im)
im, d = new()                                           # view: an eye
d.ellipse((60, 250, 964, 774), fill=255); d.ellipse((140, 322, 884, 702), fill=0); d.ellipse((372, 372, 652, 652), fill=255); d.ellipse((452, 452, 572, 572), fill=0); save("view", im)
