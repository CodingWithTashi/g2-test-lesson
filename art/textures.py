"""Makes every surface texture and the sky from noise, so nothing is downloaded. Run: python3 art/textures.py"""
import numpy as np, os
from PIL import Image, ImageDraw, ImageFilter
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "G2", "Resources", "Tex"); rng = np.random.default_rng(7)

def noise(n, beta, lo=1, hi=None, sx=1, sy=1):
    """Seamless noise with a 1/f^beta spectrum, scaled to 0..1."""
    f = np.fft.fftfreq(n) * n; k = np.hypot(*np.meshgrid(f * sx, f * sy)); k[0, 0] = 1
    a = np.where((k >= lo) & (k <= (hi or n)), k ** (-beta / 2), 0); r = np.fft.ifft2(a * np.exp(2j * np.pi * rng.random((n, n)))).real
    lo_, hi_ = np.percentile(r, [1, 99]); return np.clip((r - lo_) / (hi_ - lo_), 0, 1)
def mix(a, b, t): t = t[..., None] if np.ndim(t) == 2 else t; return np.asarray(a, float) * (1 - t) + np.asarray(b, float) * t
def save(name, rgb, alpha=None, q=90):
    im = Image.fromarray(np.clip(rgb, 0, 255).astype("uint8"))
    if alpha is not None: im.putalpha(Image.fromarray(np.clip(alpha * 255, 0, 255).astype("uint8"))); im.save(f"{OUT}/{name}.png")
    else: im.save(f"{OUT}/{name}.jpg", quality=q)
def normal(name, h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    v = np.dstack([-dx, dy, np.ones_like(h)]); v /= np.linalg.norm(v, axis=2, keepdims=True); Image.fromarray(((v * .5 + .5) * 255).astype("uint8")).save(f"{OUT}/{name}_n.png")
def blur(a, r): return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(r)), float) / 255

def asphalt():
    n = 1024; grit = noise(n, .2, 60); big = noise(n, 2.4, 1, 24); mid = noise(n, 1.2, 8, 90)
    c = mix([78, 79, 80], [112, 111, 108], grit * .75 + mid * .25); c *= (.86 + .22 * big)[..., None]
    stones = noise(n, 0, 120) > .93; c[stones] = c[stones] * 1.28
    # Thin sealed cracks where two smooth fields meet.
    w = noise(n, 2.6, 2, 40); crack = np.exp(-((w - .5) / .0035) ** 2) * (noise(n, 2.5, 1, 6) > .62); c *= (1 - .45 * blur(crack, .8))[..., None]
    save("asphalt", c); normal("asphalt", blur(grit, .6) * .8 + stones * .2 - crack, 1.1)
def concrete():
    n = 1024; c = mix([158, 155, 147], [186, 183, 174], noise(n, 1.6, 2) * .6 + noise(n, .3, 60) * .4); h = noise(n, .6, 30) * .25
    yy, xx = np.mgrid[0:n, 0:n]; joint = np.minimum(np.minimum(yy, n - yy), np.minimum(xx, n - xx)); g = np.clip(1 - joint / 7, 0, 1); c *= (1 - .55 * g)[..., None]; c *= (.93 + .12 * noise(n, 2.5, 1, 8))[..., None]
    save("concrete", c); normal("concrete", h - g, 2)
def grass():
    n = 1024; base = np.zeros((n, n, 3)); base[:] = (62, 84, 34); im = Image.fromarray(base.astype("uint8")); d = ImageDraw.Draw(im)
    tone = noise(n, 2.2, 1, 20); cols = np.array([(74, 104, 40), (98, 128, 52), (122, 146, 66), (64, 92, 38), (140, 144, 80), (88, 118, 44)])
    for i in range(52000):
        x, y = rng.random(2) * n; a = rng.normal(-np.pi / 2, .9); L = rng.uniform(7, 20); c = cols[min(5, int(rng.random() ** 1.3 * 6))] * (.72 + .5 * tone[int(y) % n, int(x) % n]) * rng.uniform(.8, 1.15)
        for ox in (0, -n, n):
            if -24 < x + ox < n + 24:
                for oy in (0, -n, n):
                    if -24 < y + oy < n + 24: d.line((x + ox, y + oy, x + ox + np.cos(a) * L, y + oy + np.sin(a) * L), fill=tuple(int(v) for v in np.clip(c, 0, 255)), width=2)
    g = np.asarray(im.filter(ImageFilter.GaussianBlur(.5)), float); save("grass", g); normal("grass", blur(g.mean(2) / 255, 1), 2.5)
def brick(name, a, b, mortar):
    n = 1024; rows = 16; cols = 5; H = n // rows; W = n / cols; c = np.zeros((n, n, 3)); h = np.zeros((n, n)); yy, xx = np.mgrid[0:n, 0:n]
    r = yy // H; xs = (xx + (r % 2) * W / 2) % n; q = (xs // W).astype(int); ex = np.minimum(xs % W, W - xs % W); ey = np.minimum(yy % H, H - yy % H); edge = np.minimum(ex, ey) + (noise(n, .8, 20) - .5) * 3
    t = rng.random((rows, cols))[r, q]; c = mix(a, b, t) * (.82 + .36 * noise(n, .7, 12))[..., None]; m = np.clip((7 - edge) / 2.5, 0, 1); c = mix(c, np.array(mortar) * (.9 + .2 * noise(n, .3, 40))[..., None], m); c *= (.9 + .2 * noise(n, 2.4, 1, 6))[..., None]
    save(name, c); normal(name, (1 - m) * .8 + noise(n, .6, 30) * .2, 2.2)
def siding():
    n = 512; yy, _ = np.mgrid[0:n, 0:n]; p = (yy % 64) / 64; c = np.ones((n, n, 3)) * (222, 219, 210); c *= (.96 + .06 * noise(n, .8, 1, 60, .2, 3))[..., None]; c *= (.80 + .2 * np.clip(p * 9, 0, 1))[..., None]; save("siding", c); normal("siding", p, 2)
def shingles():
    n = 1024; rows = 16; H = n // rows; W = n / 12; yy, xx = np.mgrid[0:n, 0:n]; r = yy // H; xs = (xx + (r % 2) * W / 2 + (r % 3) * 9) % n; q = (xs // W).astype(int); t = rng.random((rows, 12))[r, q]; p = (yy % H) / H; ex = np.minimum(xs % W, W - xs % W)
    c = mix([74, 71, 70], [112, 106, 101], t * .7 + noise(n, .2, 60) * .3); c *= (.62 + .38 * np.clip(p * 5, 0, 1))[..., None]; c *= (.72 + .28 * np.clip(ex / 4, 0, 1))[..., None]; save("shingles", c); normal("shingles", p + .2 * t, 1.6)
def bark():
    n = 512; h = noise(n, 1.4, 3, 160, 1, .22); save("bark", mix([52, 42, 34], [124, 108, 92], h)); normal("bark", h, 4)
def leaves():
    """A cluster of leaves on a clear background, for foliage cards."""
    n = 1024
    for name, pal in (("leaves", [(66, 98, 34), (88, 122, 44), (112, 146, 58), (52, 82, 30)]), ("leaves2", [(44, 78, 40), (60, 98, 50), (78, 116, 60), (36, 66, 36)])):
        im = Image.new("RGBA", (n, n), (*pal[0], 0)); d = ImageDraw.Draw(im)
        for k in range(7): a = k * .9 + .3; d.line((n / 2, n * .52, n / 2 + np.cos(a) * n * .36, n * .52 + np.sin(a) * n * .36), fill=(70, 56, 42, 255), width=7)
        N = 900
        for i in range(N):
            r = np.sqrt(rng.random()) * n * .43; a = rng.random() * 2 * np.pi; x, y = n / 2 + np.cos(a) * r, n / 2 + np.sin(a) * r; L = rng.uniform(50, 86); w = L * rng.uniform(.36, .5); t = rng.random() * 2 * np.pi; u = np.array([np.cos(t), np.sin(t)]); v = np.array([-u[1], u[0]])
            s = np.linspace(0, 1, 9); wd = np.sin(np.pi * s ** .8) * w / 2; P = np.array([x, y]) + np.outer(s * L, u); pts = [tuple(p) for p in P + np.outer(wd, v)] + [tuple(p) for p in (P - np.outer(wd, v))[::-1]]
            c = np.array(pal[rng.integers(4)]) * (.62 + .55 * i / N) * rng.uniform(.88, 1.12); d.polygon(pts, fill=(*[int(z) for z in np.clip(c, 0, 255)], 255)); d.line((tuple(P[0]), tuple(P[-1])), fill=(*[int(z) for z in np.clip(c * 1.25, 0, 255)], 255), width=2)
        a = np.asarray(im, float); rgb = a[..., :3].copy(); al = a[..., 3] / 255
        # Spread leaf colour under the clear parts, so small mip levels have no dark edge.
        f = Image.fromarray(np.dstack([rgb * al[..., None], al * 255]).astype("uint8")).filter(ImageFilter.GaussianBlur(14)); f = np.asarray(f, float); fill = f[..., :3] / np.maximum(f[..., 3:] / 255, .02); rgb = np.where(al[..., None] > .5, rgb, np.where(f[..., 3:] > 4, fill, pal[1])); save(name, rgb, al)
def plastic():
    n = 512; h = blur(noise(n, .1, 40, 130), .8); normal("grain", h, 1.3)
    yy, xx = np.mgrid[0:n, 0:n]; w = (np.sin(xx * 2 * np.pi / 16) * np.sin(yy * 2 * np.pi / 16)) * .5 + .5; c = mix([62, 64, 68], [96, 98, 102], w * .6 + noise(n, .3, 30) * .4); save("fabric", c); normal("fabric", w, 1.2)
def tower():
    n = 512; im = Image.new("RGB", (n, n), (176, 172, 164)); d = ImageDraw.Draw(im)
    for r in range(8):
        for c in range(8): x, y = c * 64, r * 64; v = int(rng.integers(70, 130)); d.rectangle((x + 8, y + 12, x + 54, y + 48), fill=(v, v + 12, v + 24)); d.rectangle((x + 4, y + 50, x + 60, y + 58), fill=(146, 144, 138))
    im.save(f"{OUT}/tower.jpg", quality=88)
def treeline():
    w, h = 2048, 256; x = np.arange(w); top = np.zeros(w)
    for k in range(1, 90): top += np.sin(2 * np.pi * k * x / w + rng.random() * 6.3) * k ** -.75 * .5
    top = (top - top.min()) / np.ptp(top); bumps = np.abs(np.sin(x * 2 * np.pi * 40 / w + 2 * np.sin(x * 2 * np.pi * 7 / w))) ; top = h * (.48 + .30 * top + .12 * bumps); yy = np.arange(h)[::-1, None]; jag = noise(2048, .9, 30)[:h] * 26
    al = np.clip((top[None] + jag - 13 - yy) / 2, 0, 1); t = noise(2048, 1.3, 12)[:h]; c = mix([58, 78, 48], [96, 116, 70], t) * (.72 + .4 * np.clip(yy / h, 0, 1))[..., None]; save("treeline", c, al)
def sky():
    W, H = 2048, 1024; N = 2048; el = (np.pi / 2 - (np.arange(H) + .5) / H * np.pi)[:, None]; az = ((np.arange(W) + .5) / W * 2 * np.pi)[None]; up = np.clip(np.sin(el), 0, 1)
    c = mix(np.array([202, 218, 232.]), np.array([66, 118, 190.]), np.broadcast_to(up ** .52, (H, W)))
    # Clouds live on a flat layer overhead, so they shrink toward the horizon as real ones do.
    f = noise(N, 2.9, 2, 420); cover = noise(N, 2.6, 1, 7); dist = 1 / np.maximum(np.sin(el), .035); k = 62.
    def look(a, lift=0): u = (np.cos(az) * np.cos(el) * dist * k * (1 + lift)) % N; v = (np.sin(az) * np.cos(el) * dist * k * (1 + lift)) % N; return a[v.astype(int) % N, u.astype(int) % N]
    dens = look(f) * .66 + look(cover) * .5; d = np.clip((dens - .60) / .20, 0, 1); thick = np.clip((look(f, .05) * .66 + look(cover, .05) * .5 - .60) / .32, 0, 1); d = d * np.clip((el / .05), 0, 1)
    cloud = mix([255, 254, 250], [172, 182, 196], thick * .85); c = mix(c, cloud, (d * d * (3 - 2 * d)) * .94)
    haze = np.exp(-np.clip(el, 0, None) / .075); c = mix(c, [206, 219, 230], np.broadcast_to(haze * .85, (H, W))); c = np.where(el[..., None] < 0, np.array([150, 158, 150.]), c)
    save("sky", c, q=93)
def blob():
    y, x = np.mgrid[-1:1:128j, -1:1:128j]; q = np.hypot(np.maximum(np.abs(x) - .45, 0), np.maximum(np.abs(y) - .62, 0)); a = np.clip(1 - q / .42, 0, 1) ** 1.6; save("blob", np.zeros((128, 128, 3)), a * .78)
if __name__ == "__main__":
    for f in (asphalt, concrete, grass, siding, shingles, bark, leaves, plastic, tower, treeline, sky, blob): f()
    brick("brick", (132, 66, 48), (164, 92, 66), (168, 160, 148)); brick("brick2", (150, 122, 96), (182, 156, 126), (178, 170, 158))
