"""Flag candidate images whose backdrop renders as an opaque square ("white box")."""
import glob
import json
import os
import sys

from PIL import Image

BASE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "art", "preview")

rows = []
for path in sorted(glob.glob(os.path.join(BASE, "*", "*.png"))):
    image = Image.open(path).convert("RGBA")
    width, height = image.size
    alpha = image.getchannel("A").load()
    margin = max(2, int(min(width, height) * 0.04))
    opaque = 0
    total = 0
    for x in range(width):
        for y in list(range(margin)) + list(range(height - margin, height)):
            total += 1
            opaque += 1 if alpha[x, y] > 250 else 0
    for y in range(margin, height - margin):
        for x in list(range(margin)) + list(range(width - margin, width)):
            total += 1
            opaque += 1 if alpha[x, y] > 250 else 0
    rows.append({
        "file": os.path.relpath(path, BASE).replace("\\", "/"),
        "border_opaque_frac": round(opaque / total, 4),
    })

flagged = [r for r in rows if r["border_opaque_frac"] > 0.05]
for row in flagged:
    print("FLAG", row["file"], row["border_opaque_frac"])
print("total", len(rows), "flagged", len(flagged))
with open(os.path.join(BASE, "alpha_report.json"), "w", encoding="utf-8") as handle:
    json.dump(rows, handle, indent=1)