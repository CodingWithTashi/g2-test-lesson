"""Measure text contrast for the colour tokens in docs/UX.md. Exits 1 if any pair is under 4.5:1."""
import re, sys
tok = dict(re.findall(r"\| `([\w-]+)` \| (#[0-9A-Fa-f]{6})", open("docs/UX.md", encoding="utf-8").read()))
def lum(h):
    c = [int(h[i:i+2], 16) / 255 for i in (1, 3, 5)]
    c = [x / 12.92 if x <= .03928 else ((x + .055) / 1.055) ** 2.4 for x in c]
    return .2126 * c[0] + .7152 * c[1] + .0722 * c[2]
bad = 0
for a, b in (("overcast-100", "asphalt-900"), ("overcast-300", "asphalt-900"), ("overcast-100", "asphalt-700"), ("asphalt-900", "paint-yellow"), ("overcast-100", "sign-green"), ("overcast-100", "safety-red")):
    hi, lo = sorted((lum(tok[a]), lum(tok[b])), reverse=True)
    r = (hi + .05) / (lo + .05); bad += r < 4.5
    print(f"{a} on {b}: {r:.1f}:1")
sys.exit(bool(bad))
