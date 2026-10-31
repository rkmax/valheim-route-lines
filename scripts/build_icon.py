"""Draws package/thunderstore/icon.png (256x256, the size Thunderstore asks for)."""
from pathlib import Path

from PIL import Image, ImageDraw

S = 256
img = Image.new("RGBA", (S, S), (38, 44, 52, 255))
d = ImageDraw.Draw(img)

# map grid
for i in range(0, S, 32):
    d.line([(i, 0), (i, S)], fill=(52, 60, 70, 255), width=2)
    d.line([(0, i), (S, i)], fill=(52, 60, 70, 255), width=2)

# route: dark border under a bright line, start and end dots
route = [(40, 212), (92, 168), (84, 112), (148, 92), (176, 140), (220, 48)]
d.line(route, fill=(10, 12, 16, 255), width=26, joint="curve")
d.line(route, fill=(255, 209, 64, 255), width=16, joint="curve")
for (x, y), r in ((route[0], 18), (route[-1], 18)):
    d.ellipse([x - r, y - r, x + r, y + r], fill=(10, 12, 16, 255))
    d.ellipse([x - r + 6, y - r + 6, x + r - 6, y + r - 6], fill=(255, 209, 64, 255))

out = Path(__file__).resolve().parent.parent / "package" / "thunderstore" / "icon.png"
img.save(out)
print(out)
